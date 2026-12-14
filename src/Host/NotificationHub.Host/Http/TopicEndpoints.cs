using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Topics.List;
using NotificationHub.Application.Features.Topics.ListSubscribers;
using NotificationHub.Application.Features.Topics.Save;
using NotificationHub.Application.Features.Topics.Subscribe;
using NotificationHub.Application.Features.Topics.Unsubscribe;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class TopicEndpoints
{
    public static IEndpointRouteBuilder MapTopicEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/topics", async (TopicDefinition topic, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(topic.TenantId);
            var result = await sender.Send(new SaveTopicCommand(topic, tid), ct);
            return result.ToHttpResult(t => Results.Created($"/api/v1/topics/{t.Key}", t));
        }).WithName("SaveTopic");

        app.MapGet("/api/v1/topics", async (string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new ListTopicsQuery(tid), ct);
            return result.ToHttpResult();
        }).WithName("ListTopics");

        app.MapPost("/api/v1/topics/{key}/subscribe", async (string key, string subscriberId, string? channel, string? address, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new SubscribeTopicCommand(key, subscriberId, tid, channel, address), ct);
            return result.ToHttpResult();
        }).WithName("SubscribeTopic");

        app.MapPost("/api/v1/topics/{key}/unsubscribe", async (string key, string subscriberId, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new UnsubscribeTopicCommand(key, subscriberId, tid), ct);
            return result.ToHttpResult();
        }).WithName("UnsubscribeTopic");

        app.MapGet("/api/v1/topics/{key}/subscribers", async (string key, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new ListTopicSubscribersQuery(key, tid), ct);
            return result.ToHttpResult();
        }).WithName("ListTopicSubscribers");

        return app;
    }
}
