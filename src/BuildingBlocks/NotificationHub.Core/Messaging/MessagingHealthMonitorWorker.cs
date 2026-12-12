using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NotificationHub.Core.Messaging;

public sealed class MessagingHealthMonitorWorker : Microsoft.Extensions.Hosting.BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<MessagingHealthOptions> _options;
    private readonly ILogger<MessagingHealthMonitorWorker> _logger;

    public MessagingHealthMonitorWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingHealthOptions> options,
        ILogger<MessagingHealthMonitorWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Messaging health monitor started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var health = scope.ServiceProvider.GetRequiredService<IMessagingHealthService>();
                var snap = await health.CheckAsync(stoppingToken);
                foreach (var alert in snap.Alerts)
                    _logger.LogWarning("MESSAGING_ALERT {Alert}", alert);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Messaging health check failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(Math.Max(10, _options.Value.PollIntervalSeconds)), stoppingToken);
        }
    }
}
