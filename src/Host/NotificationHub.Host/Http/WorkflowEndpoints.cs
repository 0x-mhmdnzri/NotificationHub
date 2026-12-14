using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Workflows.Cancel;
using NotificationHub.Application.Features.Workflows.GetRun;
using NotificationHub.Application.Features.Workflows.GetTimeline;
using NotificationHub.Application.Features.Workflows.Save;
using NotificationHub.Application.Features.Workflows.Start;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class WorkflowEndpoints
{
    public static IEndpointRouteBuilder MapWorkflowEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/workflows", async (WorkflowDefinition def, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(def.TenantId);
            var result = await sender.Send(new SaveWorkflowCommand(def, tid), ct);
            return result.ToHttpResult(d => Results.Created($"/api/v1/workflows/{d.Key}", d));
        }).WithName("SaveWorkflow");

        app.MapPost("/api/v1/workflows/start", async (WorkflowStartRequest request, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(request.TenantId);
            var result = await sender.Send(new StartWorkflowCommand(request, tid), ct);
            return result.ToHttpResult(id => Results.Accepted($"/api/v1/workflows/runs/{id}", new { runId = id }));
        }).WithName("StartWorkflow");

        app.MapGet("/api/v1/workflows/runs/{runId:guid}", async (Guid runId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var result = await sender.Send(new GetWorkflowRunQuery(runId), ct);
            return result.ToHttpResult();
        }).WithName("GetWorkflowRun");

        app.MapGet("/api/v1/workflows/runs/{runId:guid}/timeline", async (Guid runId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var result = await sender.Send(new GetWorkflowTimelineQuery(runId), ct);
            return result.ToHttpResult();
        }).WithName("GetWorkflowTimeline");

        app.MapPost("/api/v1/workflows/runs/{runId:guid}/cancel", async (Guid runId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin) is { } denied)
                return denied;
            var result = await sender.Send(new CancelWorkflowCommand(runId), ct);
            return result.ToHttpResult();
        }).WithName("CancelWorkflow");

        return app;
    }
}
