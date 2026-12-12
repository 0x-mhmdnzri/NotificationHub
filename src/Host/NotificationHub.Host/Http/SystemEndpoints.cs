using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Admin.MessagingHealth;
using NotificationHub.Core.PluginHost;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class SystemEndpoints
{
    public static WebApplication MapSystemEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/plugins", (HttpContext http, PluginLoader loader) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender, AppRoles.Reader) is { } denied)
                return denied;
            return Results.Ok(loader.LoadedPlugins.Select(p => new { p.Id, p.Name, Version = p.Version.ToString(), Capabilities = p.Capabilities }));
        }).WithName("ListPlugins");

        app.MapGet("/api/v1/admin/messaging/health", async (HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin) is { } denied)
                return denied;
            var result = await sender.Send(new GetMessagingHealthQuery(), ct);
            return result.ToHttpResult();
        }).WithName("GetMessagingHealth");

        // Runtime version (SemVer + commit) — no secrets
        app.MapGet("/api/v1/version", () =>
        {
            var asm = typeof(Program).Assembly;
            var info = asm.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .FirstOrDefault()?.InformationalVersion
                ?? asm.GetName().Version?.ToString()
                ?? "0.0.0";
            var version = info.Split('+')[0];
            var commit = info.Contains('+') ? info.Split('+', 2)[1] : (Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "local");
            return Results.Ok(new
            {
                version,
                commit = commit.Length > 12 ? commit[..12] : commit,
                product = "NotificationHub",
                environment = app.Environment.EnvironmentName
            });
        }).AllowAnonymous().WithName("GetVersion");

        return app;
    }
}
