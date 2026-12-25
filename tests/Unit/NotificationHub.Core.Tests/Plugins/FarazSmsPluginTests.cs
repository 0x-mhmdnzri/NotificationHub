using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NotificationHub.Abstractions.Models;
using NotificationHub.Abstractions.Plugins;
using NotificationHub.Plugins.Sms.FarazSms;

namespace NotificationHub.Core.Tests.Plugins;

public class FarazSmsPluginTests
{
    private const string Sent = """{"status":"success","message":"","data":{"id":6976329,"type":"simple","status":"in-queue"}}""";

    [Fact]
    public void TC_F_FARAZ_001_Contract_Identity()
    {
        var plugin = new FarazSmsPlugin();
        plugin.Id.Should().Be("sms-farazsms");
        plugin.Channel.Should().Be("sms");
        plugin.Version.Should().Be(new Version(1, 0, 0));
        plugin.Capabilities.Should().NotBeEmpty();
    }

    [Fact]
    public async Task TC_F_FARAZ_002_Send_PostsSimpleSms_AndReturnsMessageId()
    {
        var http = new StubHandler(HttpStatusCode.OK, Sent);
        var plugin = await CreateAsync(http);

        var result = await plugin.SendAsync(Message());

        result.Success.Should().BeTrue();
        result.ProviderMessageId.Should().Be("6976329");
        http.Url.Should().Be("https://api.farazsms.com/ws/v1/sms/simple");
        http.ApiKey.Should().Be("test-key");
        http.Accept.Should().Contain("application/json");
        using var sent = JsonDocument.Parse(http.Body!);
        sent.RootElement.GetProperty("text").GetString().Should().Be("Hello");
        sent.RootElement.GetProperty("recipients")[0].GetString().Should().Be("09120000000");
        sent.RootElement.GetProperty("line_number").GetString().Should().Be("90008361");
        sent.RootElement.GetProperty("number_format").GetString().Should().Be("english");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"status":"error","message":"invalid key"}""", "Unauthorized")]
    [InlineData(HttpStatusCode.OK, """{"status":"error","message":"rejected"}""", "error")]
    public async Task TC_ERR_FARAZ_003_ProviderFailure_MapsToStableErrorCode(HttpStatusCode status, string body, string code)
    {
        var plugin = await CreateAsync(new StubHandler(status, body));

        var result = await plugin.SendAsync(Message());

        result.Success.Should().BeFalse();
        result.ErrorCode.Should().Be(code);
    }

    [Fact]
    public async Task TC_ERR_FARAZ_004_NetworkFailure_DoesNotThrow()
    {
        var plugin = await CreateAsync(new StubHandler(new HttpRequestException("down")));

        (await plugin.SendAsync(Message())).ErrorCode.Should().Be("EXCEPTION");
    }

    [Fact]
    public async Task TC_ERR_FARAZ_005_MissingConfig_DoesNotCallProvider()
    {
        var http = new StubHandler(HttpStatusCode.OK, Sent);

        (await (await CreateAsync(http, apiKey: "")).SendAsync(Message())).ErrorCode.Should().Be("CONFIG_MISSING");
        (await (await CreateAsync(http, lineNumber: "")).SendAsync(Message())).ErrorCode.Should().Be("CONFIG_MISSING");
        http.Url.Should().BeNull();
    }

    private static async Task<FarazSmsPlugin> CreateAsync(StubHandler handler, string apiKey = "test-key", string lineNumber = "90008361")
    {
        var context = new Mock<IPluginContext>();
        context.SetupGet(c => c.Services).Returns(Mock.Of<IServiceProvider>());
        context.SetupGet(c => c.Logger).Returns(NullLogger.Instance);
        context.SetupGet(c => c.Configuration).Returns(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Plugins:FarazSms:ApiKey"] = apiKey,
                ["Plugins:FarazSms:LineNumber"] = lineNumber
            }).Build());

        var plugin = new FarazSmsPlugin(handler);
        await plugin.InitializeAsync(context.Object);
        return plugin;
    }

    private static RenderedNotification Message(string recipient = "09120000000", string body = "Hello") => new()
    {
        NotificationId = Guid.NewGuid(),
        Recipient = recipient,
        Subject = "",
        Body = body,
        Channel = "sms"
    };

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _response;
        private readonly Exception? _error;

        public StubHandler(HttpStatusCode status, string response)
        {
            _status = status;
            _response = response;
        }

        public StubHandler(Exception error) : this(HttpStatusCode.OK, "") => _error = error;

        public string? Url { get; private set; }
        public string? Body { get; private set; }
        public string? ApiKey { get; private set; }
        public string? Accept { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.AbsoluteUri;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            ApiKey = request.Headers.TryGetValues("Api-Key", out var keys) ? keys.FirstOrDefault() : null;
            Accept = request.Headers.Accept.ToString();
            if (_error is not null)
                throw _error;
            return new HttpResponseMessage(_status) { Content = new StringContent(_response) };
        }
    }
}
