using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Engagement.Count;
using NotificationHub.Application.Features.Engagement.ListByNotification;
using NotificationHub.Application.Features.Engagement.Track;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class EngagementEndpoints
{
    public static IEndpointRouteBuilder MapEngagementEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/engagement", async (EngagementEvent evt, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            // open/click tracking may be unauthenticated pixel; allow Sender+Admin; public track via signed links later
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender, AppRoles.Reader) is { } denied)
                return denied;
            var result = await sender.Send(new TrackEngagementCommand(evt), ct);
            return result.ToHttpResult(e => Results.Accepted($"/api/v1/notifications/{e.NotificationId}/engagement", e));
        }).WithName("TrackEngagement");

        app.MapGet("/api/v1/notifications/{id:guid}/engagement", async (Guid id, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var result = await sender.Send(new ListEngagementQuery(id), ct);
            return result.ToHttpResult();
        }).WithName("ListEngagement");

        app.MapGet("/api/v1/engagement/stats", async (DateTimeOffset? from, DateTimeOffset? to, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new CountEngagementQuery(from, to, tid), ct);
            return result.ToHttpResult();
        }).WithName("EngagementStats");

        return app;
    }
}
