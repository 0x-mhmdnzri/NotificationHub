using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NotificationHub.Core.RateLimiting;
using NotificationHub.Host.Middleware;

namespace NotificationHub.Host.Tests;

public class AuthRateLimitTests
{
    [Theory]
    [InlineData("/api/v1/auth/login", 429)]
    [InlineData("/api/v1/notifications", 200)]
    public async Task OnlyAuthRoutes_AreLimitedPerIp(string path, int statusAfterLimit)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:AuthLoginPerMinute"] = "2" }).Build();
        var limiter = new InMemoryRateLimiter();
        var middleware = new AuthRateLimitMiddleware(_ => Task.CompletedTask, NullLogger<AuthRateLimitMiddleware>.Instance);

        var statuses = new List<int>();
        for (var i = 0; i < 3; i++)
        {
            var http = new DefaultHttpContext { RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider() };
            http.Request.Path = path;
            await middleware.InvokeAsync(http, limiter, config);
            statuses.Add(http.Response.StatusCode);
        }

        statuses.Should().Equal(200, 200, statusAfterLimit);
    }
}
