using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Consents.Evaluate;
using NotificationHub.Application.Features.Consents.List;
using NotificationHub.Application.Features.Consents.Record;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class ConsentEndpoints
{
    public static IEndpointRouteBuilder MapConsentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/consents", async (ConsentRecord record, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(record.TenantId);
            var result = await sender.Send(new RecordConsentCommand(record, tid), ct);
            return result.ToHttpResult(r => Results.Created($"/api/v1/consents/{r.SubjectId}", r));
        }).WithName("RecordConsent");

        app.MapGet("/api/v1/consents/{subjectId}", async (string subjectId, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new ListConsentsQuery(subjectId, tid), ct);
            return result.ToHttpResult();
        }).WithName("ListConsents");

        app.MapPost("/api/v1/consents/evaluate", async (string subjectId, string purpose, string? channel, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender, AppRoles.Reader) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new EvaluateConsentQuery(subjectId, purpose, channel, tid), ct);
            return result.ToHttpResult();
        }).WithName("EvaluateConsent");

        return app;
    }
}
