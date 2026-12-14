using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;
using NotificationHub.Core.Identity;
using NotificationHub.Core.Persistence;
using NotificationHub.Core.Security;
using NotificationHub.Core.Templates;
using NotificationHub.Host.Auth;

namespace NotificationHub.Host.Composition;

/// <summary>Startup schema bootstrap and seeding.</summary>
public static class DatabaseInitializer
{
    /// <param name="hangfireConnectionString">Null when Hangfire is disabled.</param>
    public static async Task InitializeDatabaseAsync(this WebApplication app, string? hangfireConnectionString)
    {
        // Schema bootstrap — skip only when explicitly disabled (tests / external migrator)
        var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", true);
        if (autoMigrate)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
            var startupLog = scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("Startup");
            try
            {
                // Fail fast with a clear message if Postgres is unreachable / CS invalid
                if (!await db.Database.CanConnectAsync())
                {
                    throw new InvalidOperationException(
                        "Cannot connect to PostgreSQL with the configured ConnectionStrings:Default. " +
                        "Verify the server is running and credentials are correct.");
                }

                await db.Database.MigrateAsync();

                // Create Hangfire.PostgreSql tables under schema "hangfire" (job, jobqueue, state, server, ...)
                if (hangfireConnectionString is not null)
                {
                    try
                    {
                        await using var hfConn = new Npgsql.NpgsqlConnection(hangfireConnectionString);
                        await hfConn.OpenAsync();
                        PostgreSqlObjectsInstaller.Install(hfConn, "hangfire");
                        startupLog?.LogInformation("Hangfire PostgreSQL schema/tables ensured (schema=hangfire)");
                    }
                    catch (Exception ex)
                    {
                        startupLog?.LogError(ex, "Hangfire schema install failed — jobs may not persist until fixed");
                        throw;
                    }
                }

                await InboxDigestTopicSchema.EnsureAsync(db, startupLog);
                await IdentitySchema.EnsureAsync(db, startupLog);
                await SuperAdminSeeder.EnsureAsync(app.Services);
                await PreferenceLayoutSchema.EnsureAsync(db, startupLog);
                await BroadcastSchema.EnsureAsync(db, startupLog);
                await CdpLocalizationSchema.EnsureAsync(db, startupLog);
                var seeder = scope.ServiceProvider.GetRequiredService<TemplateSeeder>();
                await seeder.SeedDefaultsAsync();
                var keyBootstrap = scope.ServiceProvider.GetRequiredService<ApiKeyBootstrapper>();
                await keyBootstrap.EnsureBootstrapKeyAsync();
            }
            catch (Exception ex) when (ex is not InvalidOperationException)
            {
                startupLog?.LogCritical(ex,
                    "Database startup failed. ConnectionStrings:Default must point to a reachable PostgreSQL instance.");
                throw;
            }
        }
        else
        {
            app.Logger.LogWarning("Database:AutoMigrate is false — skipping MigrateAsync and seeders.");
        }
    }
}
