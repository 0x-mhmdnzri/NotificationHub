using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Preferences.Get;
using NotificationHub.Application.Features.Preferences.Save;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class PreferenceEndpoints
{
    public static IEndpointRouteBuilder MapPreferenceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/preferences/{userId}", async (string userId, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender, AppRoles.Reader) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new GetPreferencesQuery(userId, tid), ct);
            return result.ToHttpResult();
        }).WithName("GetPreferences");

        app.MapPut("/api/v1/preferences", async (UserPreference pref, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            pref = pref with { TenantId = http.ResolveTenantId(pref.TenantId) };
            var result = await sender.Send(new SavePreferencesCommand(pref), ct);
            return result.ToHttpResult();
        }).WithName("SavePreferences");

        return app;
    }
}
