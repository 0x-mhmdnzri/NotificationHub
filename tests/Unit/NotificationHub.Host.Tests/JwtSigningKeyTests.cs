using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NotificationHub.Host.Auth;
using NotificationHub.Host.Security;

namespace NotificationHub.Host.Tests;

public class JwtSigningKeyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_WithoutAStrongKey_IsRefused(string? key)
        => FluentActions.Invoking(() => Configure(key))
            .Should().Throw<InvalidOperationException>().WithMessage("*Auth:Jwt:SigningKey*");

    [Theory]
    [InlineData(32)]
    [InlineData(100)] // longer than the HMAC block: issuing used to truncate it, validating did not
    public void IssuedToken_IsAcceptedByTheBearerHandler(int keyLength)
    {
        var key = new string('k', keyLength);
        var options = new JwtTokenOptions { SigningKey = key };
        var token = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            options.Issuer, options.Audience, expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(options.CreateSecurityKey(), SecurityAlgorithms.HmacSha256)));

        using var services = Configure(key);
        var bearer = services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);

        FluentActions.Invoking(() => new JwtSecurityTokenHandler().ValidateToken(token, bearer.TokenValidationParameters, out _))
            .Should().NotThrow();
    }

    private static ServiceProvider Configure(string? key)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:Jwt:SigningKey"] = key }).Build();
        return new ServiceCollection().AddLogging().AddNotificationHubJwtBearer(config).BuildServiceProvider();
    }
}
