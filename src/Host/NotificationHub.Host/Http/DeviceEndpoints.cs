using MediatR;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Devices.List;
using NotificationHub.Application.Features.Devices.Register;
using NotificationHub.Application.Features.Devices.Unregister;
using NotificationHub.Domain.Preferences.ValueObjects;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Http;

public static class DeviceEndpoints
{
    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/devices", async (RegisterDeviceRequest request, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(request.TenantId);
            var result = await sender.Send(new RegisterDeviceCommand(request, tid), ct);
            return result.ToHttpResult(d => Results.Created($"/api/v1/devices/{d.UserId}", d));
        }).WithName("RegisterDevice");

        app.MapDelete("/api/v1/devices", async (string userId, string token, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new UnregisterDeviceCommand(userId, token, tid), ct);
            return result.ToHttpResult();
        }).WithName("UnregisterDevice");

        app.MapGet("/api/v1/devices/{userId}", async (string userId, string? tenantId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            if (http.RequireRoles(AppRoles.Admin, AppRoles.Reader, AppRoles.Sender) is { } denied)
                return denied;
            var tid = http.ResolveTenantId(tenantId);
            var result = await sender.Send(new ListDevicesQuery(userId, tid), ct);
            return result.ToHttpResult();
        }).WithName("ListDevices");

        return app;
    }
}
