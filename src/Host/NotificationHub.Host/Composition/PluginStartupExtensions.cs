using NotificationHub.Abstractions.Plugins;
using NotificationHub.Core.PluginHost;

namespace NotificationHub.Host.Composition;

public static class PluginStartupExtensions
{
    /// <summary>Initializes and starts every registered plugin, then hands it to the <see cref="PluginLoader"/>.</summary>
    public static async Task StartPluginsAsync(this WebApplication app)
    {
        using (var scope = app.Services.CreateScope())
        {
            var loader = scope.ServiceProvider.GetRequiredService<PluginLoader>();
            var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var ctx = new SimplePluginContext(scope.ServiceProvider, config, loggerFactory.CreateLogger("PluginContext"));
            foreach (var plugin in scope.ServiceProvider.GetServices<IPlugin>())
            {
                await plugin.InitializeAsync(ctx);
                await plugin.StartAsync();
                loader.Register(plugin);
            }
        }
    }
}
