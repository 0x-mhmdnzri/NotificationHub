using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NotificationHub.Core.DependencyInjection;
using NotificationHub.Core.Routing;
using NotificationHub.Core.Templates;

namespace NotificationHub.Core.Tests.Routing;

public class PlatformRegistrationTests
{
    [Theory]
    [InlineData(typeof(IProviderHealthTracker), typeof(CircuitBreakerProviderHealthTracker))]
    [InlineData(typeof(ITemplateStore), typeof(PostgresTemplateStore))]
    public void AddCorePlatform_RegistersOnlyTheProductionImplementation(Type service, Type implementation)
        => new ServiceCollection().AddCorePlatform()
            .Where(d => d.ServiceType == service)
            .Should().ContainSingle().Which.ImplementationType.Should().Be(implementation);
}
