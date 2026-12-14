using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NotificationHub.Abstractions.Channels;
using NotificationHub.Abstractions.Models;
using NotificationHub.Core.PluginHost;

namespace NotificationHub.Core.Routing;

/// <summary>
/// Orders providers by preferred config, then health. Open for alternative strategies via IProviderRouter (OCP).
/// </summary>
public sealed class HealthAwareProviderRouter : IProviderRouter
{
    private readonly PluginLoader _pluginLoader;
    private readonly IProviderHealthTracker _health;
    private readonly Dictionary<string, ChannelPolicy> _channelPolicies;
    private readonly ProviderHealthOptions _healthOptions;
    private readonly ILogger<HealthAwareProviderRouter> _logger;

    public HealthAwareProviderRouter(
        PluginLoader pluginLoader,
        IProviderHealthTracker health,
        IOptions<ProviderOptions> providerOptions,
        IOptions<ProviderHealthOptions> healthOptions,
        ILogger<HealthAwareProviderRouter> logger)
    {
        _pluginLoader = pluginLoader;
        _health = health;
        var options = providerOptions.Value;
        _channelPolicies = new(StringComparer.OrdinalIgnoreCase)
        {
            ["email"] = new(options.PreferredEmailProvider, options.EmailFallbackOrder),
            ["sms"] = new(options.PreferredSmsProvider, options.SmsFallbackOrder)
        };
        _healthOptions = healthOptions.Value;
        _logger = logger;
    }

    public IReadOnlyList<IChannelPlugin> Resolve(string channel, string? preferredProvider, bool allowFallback)
    {
        var all = _pluginLoader.LoadedPlugins.OfType<IChannelPlugin>()
            .Where(p => p.Channel.Equals(channel, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (all.Count == 0)
            return all;

        var policy = _channelPolicies.GetValueOrDefault(channel)
            ?? new ChannelPolicy(null, all.Select(p => p.Id).ToArray());
        var configuredOrder = policy.Order;
        if (!string.IsNullOrWhiteSpace(preferredProvider))
            configuredOrder = PutFirst(preferredProvider, policy.Order, StringComparison.OrdinalIgnoreCase);
        else if (!string.IsNullOrEmpty(policy.Preferred))
            configuredOrder = PutFirst(policy.Preferred, policy.Order, StringComparison.Ordinal);

        var ordered = configuredOrder
            .Select(id => all.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase)))
            .Where(p => p is not null)
            .Cast<IChannelPlugin>()
            .ToList();

        foreach (var p in all.Where(p => ordered.All(o => o.Id != p.Id)))
            ordered.Add(p);

        if (_healthOptions.DeprioritizeUnhealthy && ordered.Count > 1)
        {
            var healthy = new List<IChannelPlugin>();
            var unhealthy = new List<IChannelPlugin>();
            foreach (var plugin in ordered)
            {
                var snap = _health.GetHealth(plugin.Id, channel);
                if (snap.IsHealthy)
                    healthy.Add(plugin);
                else
                {
                    unhealthy.Add(plugin);
                    _logger.LogWarning(
                        "Provider {ProviderId} deprioritized (successRate={Rate}, samples={Samples})",
                        plugin.Id, snap.SuccessRate, snap.TotalSamples);
                }
            }
            ordered = healthy.Concat(unhealthy).ToList();
        }

        if (!allowFallback && ordered.Count > 1)
            return ordered.Take(1).ToList();

        return ordered;
    }

    private static string[] PutFirst(string id, string[] order, StringComparison comparison)
        => [id, .. order.Where(x => !x.Equals(id, comparison))];

    private sealed record ChannelPolicy(string? Preferred, string[] Order);
}
