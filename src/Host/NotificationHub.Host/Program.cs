using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using NotificationHub.Abstractions.Models;
using NotificationHub.Abstractions.Plugins;
using NotificationHub.Application.Abstractions;
using NotificationHub.Application.Behaviors;
using NotificationHub.Core.Auth;
using NotificationHub.Core.Campaigns;
using NotificationHub.Core.Compliance;
using NotificationHub.Core.DeliveryFlow;
using NotificationHub.Core.DependencyInjection;
using NotificationHub.Core.Digest;
using NotificationHub.Core.Identity;
using NotificationHub.Core.Inbox;
using NotificationHub.Core.Messaging;
using NotificationHub.Core.Persistence;
using NotificationHub.Core.Queue;
using NotificationHub.Core.RateLimiting;
using NotificationHub.Core.Routing;
using NotificationHub.Core.Scheduling;
using NotificationHub.Core.Workflow;
using NotificationHub.Host.Auth;
using NotificationHub.Host.Composition;
using NotificationHub.Host.Configuration;
using NotificationHub.Host.Http;
using NotificationHub.Host.Middleware;
using NotificationHub.Host.Performance;
using NotificationHub.Host.Security;
using NotificationHub.Infrastructure.DependencyInjection;
using NotificationHub.Infrastructure.Messaging.Integration;
using NotificationHub.Plugins.Chat.Bale;
using NotificationHub.ServiceDefaults;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Ensure appsettings*.json are loaded from the Host project (and output) directory.
// After solution restructure, wrong ContentRoot can miss ConnectionStrings in Development JSON.
var configDir = builder.Environment.ContentRootPath;
builder.Configuration
    .AddJsonFile(Path.Combine(configDir, "appsettings.json"), optional: true, reloadOnChange: true)
    .AddJsonFile(Path.Combine(configDir, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true);
var baseDir = AppContext.BaseDirectory;
if (!string.Equals(baseDir.TrimEnd(Path.DirectorySeparatorChar), configDir.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
{
    builder.Configuration
        .AddJsonFile(Path.Combine(baseDir, "appsettings.json"), optional: true, reloadOnChange: true)
        .AddJsonFile(Path.Combine(baseDir, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true);
}
// Environment variables always win over JSON (Aspire injects ConnectionStrings__notificationdb)
builder.Configuration.AddEnvironmentVariables();

builder.AddHighLoadRuntimeTuning();


// Serilog + OTEL (Jaeger via OTLP) + health checks + service discovery
builder.AddNotificationHubDefaults();

// SEC-26: limit request body size (DoS)
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 2 * 1024 * 1024); // 2 MB

builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
    o.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient("webhooks", c =>
{
    c.Timeout = TimeSpan.FromSeconds(10);
});

// sendMessage is not idempotent: no transport-level retries (the orchestrator owns retry).
// The URL carries the bot token, so HttpClient must not log it.
#pragma warning disable EXTEXP0001
builder.Services.AddHttpClient(BalePlugin.HttpClientName).RemoveAllResilienceHandlers().RemoveAllLoggers();
#pragma warning restore EXTEXP0001

// SEC-16 CORS — only when origins are configured
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();
if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(o => o.AddPolicy("AppCors", p =>
        p.WithOrigins(corsOrigins)
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
            .WithHeaders("Content-Type", "X-Api-Key", "X-Correlation-ID", "Authorization", "X-Tenant-Id", "Accept")
            .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));
}

// Prefer known proxies' X-Forwarded-For when Admin IP allowlist is used
// SEC-25: only trust configured proxies (empty = do not trust arbitrary X-Forwarded-For)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    var proxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
    foreach (var px in proxies)
    {
        if (System.Net.IPAddress.TryParse(px, out var ip))
            options.KnownProxies.Add(ip);
    }
    // If no proxies configured, still clear defaults but RequireHeaderSymmetry stays false.
    // Operators MUST set ForwardedHeaders:KnownProxies in production behind a load balancer.
});

// ConnectionStrings from appsettings.{Environment}.json, Aspire (notificationdb), or env.
// Base appsettings.json may have empty Default — must not block Development / Aspire keys.
var cs = ConnectionStringResolver.ResolvePostgres(builder.Configuration);
if (string.IsNullOrWhiteSpace(cs))
{
    var envName = builder.Environment.EnvironmentName;
    throw new InvalidOperationException(
        $"PostgreSQL connection string is missing for environment '{envName}'. " +
        "Checked keys: ConnectionStrings:Default | notificationdb | postgres (appsettings + Aspire). " +
        "For local run set ASPNETCORE_ENVIRONMENT=Development (loads appsettings.Development.json) " +
        "or set ConnectionStrings__Default / DATABASE_URL. " +
        "ContentRoot: " + builder.Environment.ContentRootPath);
}

Console.WriteLine(
    $"[Startup] PostgreSQL from {ConnectionStringResolver.PostgresSourceKey(builder.Configuration)} " +
    $"(Environment={builder.Environment.EnvironmentName}, ContentRoot={builder.Environment.ContentRootPath})");

builder.Services.AddDbContextPool<NotificationDbContext>(opt =>
{
    opt.UseNpgsql(cs, n => { n.EnableRetryOnFailure(3); n.CommandTimeout(15); });
    // Identity entities are mapped in OnModelCreating + ensured via IdentitySchema SQL;
    // no EF migration snapshot yet for those tables (same pattern as *Schema).
    opt.ConfigureWarnings(w =>
        w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
});

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<ProviderOptions>(builder.Configuration.GetSection("Providers"));
builder.Services.Configure<ProviderHealthOptions>(builder.Configuration.GetSection(ProviderHealthOptions.SectionName));
builder.Services.Configure<CircuitBreakerOptions>(builder.Configuration.GetSection(CircuitBreakerOptions.SectionName));

var hangfireEnabled = builder.AddHangfireMessaging(cs);

// Aspire role flags (default true for monolithic Host)
var runOutbox = builder.Configuration.GetValue("Workers:RunOutboxRelay", true);
var runMessagingHealth = builder.Configuration.GetValue("Workers:RunMessagingHealthMonitor", true);
var runCampaign = builder.Configuration.GetValue("Workers:RunCampaignDispatch", true);
var runDigest = builder.Configuration.GetValue("Workers:RunDigest", true);
var runRetention = builder.Configuration.GetValue("Workers:RunRetention", true);
var runDelivery = builder.Configuration.GetValue("Workers:RunDeliveryConsumer", true);
var runScheduled = builder.Configuration.GetValue("Workers:RunScheduled", true);
var runWorkflow = builder.Configuration.GetValue("Workers:RunWorkflow", true);

if (runOutbox)
    builder.Services.Configure<OutboxRelayOptions>(builder.Configuration.GetSection(OutboxRelayOptions.SectionName));
if (builder.Configuration.GetValue("HangfireMessaging:KeepRelayWorker", true) ||
    !builder.Configuration.GetValue("HangfireMessaging:Enabled", true))
{
    builder.Services.AddHostedService<OutboxRelayWorker>();
}
builder.Services.Configure<MessagingHealthOptions>(builder.Configuration.GetSection(MessagingHealthOptions.SectionName));
if (runMessagingHealth)
    builder.Services.AddHostedService<MessagingHealthMonitorWorker>();

var redisCs = ConnectionStringResolver.ResolveRedis(builder.Configuration);

// --- Scrutor: Core platform (services, workflow, security, templates, providers) ---
builder.Services.AddCorePlatform();

// RabbitMQ + integration publisher (explicit conditional wiring)
builder.Services.AddSingleton<RabbitMqNotificationQueue>();
builder.Services.AddSingleton<IIntegrationEventPublisher>(sp =>
{
    var q = sp.GetService<RabbitMqNotificationQueue>();
    return q is null
        ? new NullIntegrationEventPublisher()
        : new RabbitMqIntegrationEventPublisher(q);
});
builder.Services.AddIntegrationMessaging();

if (!string.IsNullOrWhiteSpace(redisCs))
{
    builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ =>
    {
        var opts = StackExchange.Redis.ConfigurationOptions.Parse(redisCs);
        opts.AbortOnConnectFail = false;
        opts.ConnectTimeout = 3000;
        opts.ConnectRetry = 2;
        return StackExchange.Redis.ConnectionMultiplexer.Connect(opts);
    });
    builder.Services.AddSingleton<IRateLimiter, RedisRateLimiter>();
    builder.Services.AddSingleton<IInboxEventBus, RedisInboxEventBus>();
}
else
{
    builder.Services.AddSingleton<IRateLimiter, InMemoryRateLimiter>();
    builder.Services.AddSingleton<IInboxEventBus, InMemoryInboxEventBus>();
}

builder.Services.Configure<CampaignDispatchOptions>(builder.Configuration.GetSection(CampaignDispatchOptions.SectionName));
if (runCampaign)
    builder.Services.AddHostedService<CampaignDispatchWorker>();
if (runDigest)
    builder.Services.AddHostedService<DigestFlushWorker>();
builder.Services.Configure<OidcOptions>(builder.Configuration.GetSection(OidcOptions.SectionName));
builder.Services.AddHttpClient("workflow-http", c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.Configure<RetentionOptions>(builder.Configuration.GetSection(RetentionOptions.SectionName));
if (runRetention)
    builder.Services.AddHostedService<RetentionBackgroundWorker>();

// CQRS Application + pipeline (MediatR owns handlers; Scrutor owns domain ports)
builder.Services.AddInfrastructureCqrs();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IRequestContext, HttpRequestContext>();
builder.Services.AddNotificationHubJwtBearer(builder.Configuration);
builder.Services.AddScoped<INotificationFlowService, NotificationFlowService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ISessionService, SessionService>();


if (runDelivery)
    builder.Services.AddHostedService<NotificationBackgroundWorker>();
if (runScheduled)
    builder.Services.AddHostedService<ScheduledNotificationWorker>();
if (runWorkflow)
    builder.Services.AddHostedService<WorkflowBackgroundWorker>();

// Channel plugins via Scrutor (IPlugin, Singleton, multi-registration)
builder.Services.AddChannelPlugins();

var app = builder.Build();

if (hangfireEnabled)
    app.UseHangfireMessaging();

app.UseSerilogRequestLogging();

await app.InitializeDatabaseAsync(hangfireEnabled ? cs : null);

// ---------------------------------------------------------------------------
// Middleware order (ASP.NET Core best practice / "Hidden Bug in Program.cs"):
// 1. ForwardedHeaders   — correct scheme/IP behind proxy
// 2. ExceptionHandler   — catch failures early (outermost)
// 3. CorrelationId      — available for error logs
// 4. HSTS / HTTPS       — transport security (non-Development)
// 5. Security headers
// 6. Response compression
// 7. Static/Swagger (dev)
// 8. Routing
// 9. CORS               — before Auth so preflight OPTIONS succeeds
// 10. Admin IP allowlist, then per-IP rate limit on login/register/refresh and session routes
// 11. Authentication    — ApiKeyAuthMiddleware (custom AuthN)
// 12. Authorization     — enforced in endpoints + MediatR [AuthorizeRoles]
// 13. Map endpoints
// ---------------------------------------------------------------------------
app.UseForwardedHeaders();

// Exception handler near the top so downstream middleware/endpoint failures are captured
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseResponseCompression();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

// CORS must run before authentication so browser preflight is not blocked by 401
if (corsOrigins.Length > 0)
    app.UseCors("AppCors");

app.UseMiddleware<AdminIpAllowlistMiddleware>();
app.UseMiddleware<AuthRateLimitMiddleware>();

// AuthN (API key) — equivalent to UseAuthentication for this API
app.UseAuthentication();
app.UseMiddleware<ApiKeyAuthMiddleware>();
// Bridge JWT principal → AuthContext for RequireRoles on domain endpoints
app.UseMiddleware<JwtAuthContextMiddleware>();
app.UseAuthorization();
// AuthZ: RequireRoles on endpoints + AuthorizationBehavior on MediatR commands

await app.StartPluginsAsync();

app.MapAccountAuthEndpoints();
app.MapIdentityAuthEndpoints();
app.MapOrganizationAdminEndpoints();
app.MapSessionEndpoints();
app.MapNotificationEndpoints();
app.MapTemplateEndpoints();
app.MapPreferenceEndpoints();
app.MapWebhookEndpoints();
app.MapConsentEndpoints();
app.MapWorkflowEndpoints();
app.MapSegmentEndpoints();
app.MapEngagementEndpoints();
app.MapDeviceEndpoints();
app.MapTopicEndpoints();
app.MapCampaignEndpoints();
app.MapSystemEndpoints();
app.MapNotificationHubHealthEndpoints();

app.Run();
