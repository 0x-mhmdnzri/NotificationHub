using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NotificationHub.ServiceDefaults;
using OpenTelemetry;
using OpenTelemetry.Trace;

namespace NotificationHub.Host.Tests;

public class TracingRedactionTests
{
    [Fact]
    public async Task OutgoingHttpSpans_DoNotContainTheUrlPath()
    {
        var spans = new Collector();
        var builder = new HostApplicationBuilder();
        builder.ConfigureOpenTelemetry();
        builder.Services.ConfigureOpenTelemetryTracerProvider(t => t.AddProcessor(spans));
        using var host = builder.Build();
        _ = host.Services.GetRequiredService<TracerProvider>();

        // Port without a listener: the span is created and fails, as with an unreachable provider.
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        using var http = new HttpClient();
        await FluentActions.Awaiting(() => http.GetAsync($"http://127.0.0.1:{port}/botSECRET/sendMessage"))
            .Should().ThrowAsync<HttpRequestException>();

        var span = spans.Ended.Should().ContainSingle(a => Equals(a.GetTagItem("server.port"), port)).Subject;
        span.GetTagItem("url.full").Should().Be($"http://127.0.0.1:{port}");
        span.DisplayName.Should().NotContain("SECRET");
        span.TagObjects.Select(t => t.Value?.ToString()).Should().NotContain(v => v != null && v.Contains("SECRET"));
        span.Events.SelectMany(e => e.Tags).Select(t => t.Value?.ToString()).Should().NotContain(v => v != null && v.Contains("SECRET"));
    }

    private sealed class Collector : BaseProcessor<Activity>
    {
        public ConcurrentQueue<Activity> Ended { get; } = new();
        public override void OnEnd(Activity data) => Ended.Enqueue(data);
    }
}
