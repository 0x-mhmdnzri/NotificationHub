using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Segments.Get;
using NotificationHub.Application.Features.Segments.Match;
using NotificationHub.Application.Features.Segments.Save;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class SegmentEndpoints
{
    public static IEndpointRouteBuilder MapSegmentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/segments", async (SegmentDefinition segment, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(segment.TenantId);
            var result = await sender.Send(new SaveSegmentCommand(segment, tid), ct);
            return result.ToHttpResult(s => Results.Created($"/api/v1/segments/{s.Key}", s));
        }).WithName("SaveSegment");

        app.MapGet("/api/v1/segments/{key}", async (string key, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new GetSegmentQuery(key, tid), ct);
            return result.ToHttpResult();
        }).WithName("GetSegment");

        app.MapPost("/api/v1/segments/{key}/match", async (string key, Dictionary<string, object?> attributes, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new MatchSegmentQuery(key, attributes, tid), ct);
            return result.ToHttpResult(m => Results.Ok(new { match = m }));
        }).WithName("MatchSegment");

        return app;
    }
}
