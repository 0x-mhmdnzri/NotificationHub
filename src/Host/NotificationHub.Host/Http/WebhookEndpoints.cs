using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Webhooks.Create;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class WebhookEndpoints
{
    public static IEndpointRouteBuilder MapWebhookEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/webhooks", async (WebhookSubscription sub, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin) is { } denied)
                return denied;
            var tenantId = http.ResolveTenantId(sub.TenantId);
            var result = await sender.Send(new CreateWebhookCommand(sub, tenantId), ct);
            return result.ToHttpResult(w => Results.Created($"/api/v1/webhooks/{w.Id}", w));
        }).WithName("CreateWebhook");

        return app;
    }
}
