using FluentValidation;
using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Abstractions;
using NotificationHub.Application.Features.Notifications.Accept;
using NotificationHub.Application.Features.Notifications.GetStatus;
using NotificationHub.Application.Features.Notifications.SendSync;
using NotificationHub.Core.DeliveryFlow;
using NotificationHub.Core.RateLimiting;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/notifications", async (
            NotificationRequest request, HttpContext http, ISender sender, IRateLimiter rl, IConfiguration config, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tenantId = http.ResolveTenantId(request.TenantId);
            var limit = config.GetValue("RateLimiting:PerMinute", 120);
            if (!await rl.IsAllowedAsync($"tenant:{tenantId ?? "default"}:{request.Channel ?? "any"}", limit, ct))
                return Results.StatusCode(429);

            try
            {
                var result = await sender.Send(new AcceptNotificationCommand(request, tenantId), ct);
                return result.ToHttpResult(r =>
                    r.Status == nameof(DeliveryStatus.Suppressed) || r.Status == "Suppressed"
                        ? Results.Ok(new { id = r.NotificationId, status = r.Status, reason = r.Reason })
                        : Results.Accepted($"/api/v1/notifications/{r.NotificationId}", new { id = r.NotificationId, status = r.Status }));
            }
            catch (ValidationException vex)
            {
                return Results.BadRequest(new { error = "validation_failed", details = vex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }) });
            }
        }).WithName("SendNotification");

        app.MapPost("/api/v1/notifications/sync", async (NotificationRequest request, HttpContext http, ISender sender, IRateLimiter rl, IConfiguration config, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tenantId = http.ResolveTenantId(request.TenantId);
            var limit = config.GetValue("RateLimiting:PerMinute", 60);
            if (!await rl.IsAllowedAsync($"tenant:{tenantId ?? "default"}:sync", limit, ct))
                return Results.StatusCode(429);
            var result = await sender.Send(new SendNotificationSyncCommand(request, tenantId), ct);
            return result.ToHttpResult();
        }).WithName("SendNotificationSync");

        app.MapGet("/api/v1/notifications/flow", async (HttpContext http, INotificationFlowService flow, CancellationToken ct) =>
        {
            var auth = http.GetAuthContext();
            if (auth is null)
                return Results.Unauthorized();
            var take = 80;
            if (int.TryParse(http.Request.Query["take"], out var tq))
                take = tq;
            var tenant = auth.IsAdmin ? http.Request.Query["tenantId"].FirstOrDefault() ?? auth.TenantId : auth.TenantId;
            var snap = await flow.GetSnapshotAsync(tenant, take, ct);
            return Results.Ok(snap);
        }).WithName("GetNotificationFlow");

        app.MapGet("/api/v1/notifications/{id:guid}", async (Guid id, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var auth = http.GetAuthContext();
            var result = await sender.Send(new GetNotificationStatusQuery(id, auth?.TenantId, auth?.IsAdmin ?? false), ct);
            return result.ToHttpResult();
        }).WithName("GetNotificationStatus");

        return app;
    }
}
