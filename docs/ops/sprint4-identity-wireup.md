# Sprint 4 wire-up

## Program.cs (API Host)

```csharp
app.UseMiddleware<AuthRateLimitMiddleware>(); // after AdminIpAllowlist, before authentication
app.MapIdentityAuthEndpoints();
app.MapSessionEndpoints();
app.MapOrganizationAdminEndpoints();
```

## DI

`SessionService` registered via Scrutor (`*Service` → interface).

## Identity host

- Configure `Identity:Signing:RsaPrivateKeyPem` + `KeyId` in production.
- Expose JWKS for API `AddNotificationHubJwtBearer` Authority validation.
- On token issue: call `ISessionService.CreateAsync` with raw refresh (hash only stored).
- On refresh: `RotateRefreshTokenAsync` — single-use rotation, fail-closed on reuse.

## Rate limits

Per client IP: `RateLimiting:AuthLoginPerMinute` (default 10) for login / register / refresh, `RateLimiting:AuthSensitivePerMinute` (default 20) for invite / switch / logout / sessions.

## OpenAPI

See `docs/openapi/identity-v1-freeze.md` — clients should be generated from this contract.
