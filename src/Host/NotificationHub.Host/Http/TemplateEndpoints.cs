using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Templates.Delete;
using NotificationHub.Application.Features.Templates.GetByKey;
using NotificationHub.Application.Features.Templates.List;
using NotificationHub.Application.Features.Templates.Preview;
using NotificationHub.Application.Features.Templates.Save;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class TemplateEndpoints
{
    public static IEndpointRouteBuilder MapTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/templates", async (TemplateDefinition t, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            t = t with { TenantId = http.ResolveTenantId(t.TenantId) };
            var result = await sender.Send(new SaveTemplateCommand(t), ct);
            return result.ToHttpResult(saved => Results.Created($"/api/v1/templates/{saved.Key}", saved));
        }).WithName("SaveTemplate");

        app.MapGet("/api/v1/templates/{key}", async (string key, string channel, string? locale, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new GetTemplateQuery(key, channel, locale ?? "en", tid), ct);
            return result.ToHttpResult();
        }).WithName("GetTemplate");

        app.MapGet("/api/v1/templates", async (string? tenantId, string? channel, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new ListTemplatesQuery(tid, channel), ct);
            return result.ToHttpResult();
        }).WithName("ListTemplates");

        app.MapDelete("/api/v1/templates/{key}", async (string key, string channel, string? locale, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new DeleteTemplateCommand(key, channel, locale ?? "en", tid), ct);
            return result.ToHttpResult();
        }).WithName("DeleteTemplate");

        app.MapPost("/api/v1/templates/preview", async (NotificationRequest request, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(request.TenantId);
            var result = await sender.Send(new PreviewTemplateQuery(request, tid), ct);
            return result.ToHttpResult();
        }).WithName("PreviewTemplate");

        return app;
    }
}
