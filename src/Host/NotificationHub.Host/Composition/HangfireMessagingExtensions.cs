using Hangfire;
using Hangfire.PostgreSql;
using NotificationHub.Core.Messaging;
using NotificationHub.Host.Hangfire;
using NotificationHub.Infrastructure.DependencyInjection;
using NotificationHub.Infrastructure.HangfireJobs;

namespace NotificationHub.Host.Composition;

/// <summary>Hangfire wiring: durable outbox dispatch servers, dashboard and reconciliation job.</summary>
public static class HangfireMessagingExtensions
{
    /// <summary>Registers Hangfire when enabled, otherwise the no-op scheduler. Returns whether it is enabled.</summary>
    public static bool AddHangfireMessaging(this WebApplicationBuilder builder, string connectionString)
    {
        builder.Services.Configure<HangfireMessagingOptions>(builder.Configuration.GetSection(HangfireMessagingOptions.SectionName));
        var hangfireEnabled = builder.Configuration.GetValue("HangfireMessaging:Enabled", true);
        if (hangfireEnabled)
        {
            builder.Services.AddHangfire(cfg => cfg
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString), new PostgreSqlStorageOptions
                {
                    // Explicit schema so tables appear under "hangfire" in PostgreSQL (pgAdmin / \dn)
                    SchemaName = "hangfire",
                    PrepareSchemaIfNecessary = true,
                    QueuePollInterval = TimeSpan.FromSeconds(2),
                    InvisibilityTimeout = TimeSpan.FromMinutes(30),
                    JobExpirationCheckInterval = TimeSpan.FromHours(1),
                    CountersAggregateInterval = TimeSpan.FromMinutes(5)
                }));
            var hfOpts = builder.Configuration.GetSection(HangfireMessagingOptions.SectionName).Get<HangfireMessagingOptions>()
                         ?? new HangfireMessagingOptions();
            var criticalWorkers = hfOpts.CriticalWorkerCount > 0
                ? hfOpts.CriticalWorkerCount
                : Math.Max(4, Environment.ProcessorCount);
            var standardWorkers = hfOpts.StandardWorkerCount > 0
                ? hfOpts.StandardWorkerCount
                : Math.Max(2, Environment.ProcessorCount);

            if (hfOpts.DedicatedCriticalServer)
            {
                builder.Services.AddHangfireServer(options =>
                {
                    options.ServerName = $"critical-{Environment.MachineName}";
                    options.Queues = new[] { MessagingQueues.Critical };
                    options.WorkerCount = criticalWorkers;
                });
                builder.Services.AddHangfireServer(options =>
                {
                    options.ServerName = $"standard-{Environment.MachineName}";
                    options.Queues = new[] { MessagingQueues.Notifications, MessagingQueues.Outbox, MessagingQueues.Default };
                    options.WorkerCount = standardWorkers;
                });
            }
            else
            {
                builder.Services.AddHangfireServer(options =>
                {
                    options.ServerName = $"all-{Environment.MachineName}";
                    options.Queues = new[] { MessagingQueues.Critical, MessagingQueues.Notifications, MessagingQueues.Outbox, MessagingQueues.Default };
                    options.WorkerCount = Math.Max(criticalWorkers, standardWorkers);
                });
            }
            builder.Services.AddHangfireJobs();
            builder.Services.AddSingleton<IOutboxDispatchScheduler, HangfireOutboxDispatchScheduler>();
        }
        else
        {
            builder.Services.AddSingleton<IOutboxDispatchScheduler, NullOutboxDispatchScheduler>();
        }

        return hangfireEnabled;
    }

    public static void UseHangfireMessaging(this WebApplication app)
    {
        app.UseMiddleware<HangfireDashboardRateLimitMiddleware>();
        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            // API key auth (same keys as REST). Header X-Api-Key or ?api_key= — requires Admin by default.
            Authorization = [new HangfireApiKeyAuthorizationFilter()],
            DashboardTitle = "NotificationHub Jobs"
        });
        var reconMinutes = app.Configuration.GetValue("HangfireMessaging:ReconciliationIntervalMinutes", 2);
        RecurringJob.AddOrUpdate<OutboxReconciliationJob>(
            "outbox-reconciliation",
            j => j.ReconcileAsync(CancellationToken.None),
            "*/" + Math.Clamp(reconMinutes, 1, 60) + " * * * *");
    }
}
