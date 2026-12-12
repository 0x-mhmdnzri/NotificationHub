using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NotificationHub.Abstractions.Models;
using NotificationHub.Abstractions.Plugins;
using NotificationHub.Plugins.Chat.Bale;

namespace NotificationHub.Core.Tests.Plugins;

public class BalePluginTests
{
    private const string Sent = """{"ok":true,"result":{"message_id":42}}""";

    [Fact]
    public async Task TC_F_BALE_001_Send_PostsPlainText_AndReturnsMessageId()
    {
        var http = new StubHandler(HttpStatusCode.OK, Sent);
        var plugin = await CreateAsync(http);

        var result = await plugin.SendAsync(Message(subject: "Hi", body: "a<b>"));

        result.Success.Should().BeTrue();
        result.ProviderId.Should().Be("chat-bale");
        result.ProviderMessageId.Should().Be("42");
        http.Url.Should().Be("https://tapi.bale.ai/bot1:test/sendMessage");
        using var sent = JsonDocument.Parse(http.Body!);
        sent.RootElement.GetProperty("chat_id").GetInt64().Should().Be(123);
        sent.RootElement.GetProperty("text").GetString().Should().Be("Hi\na<b>");
    }

    [Fact]
    public async Task TC_F_BALE_002_Send_Username_AndLongText_AreSupported()
    {
        var http = new StubHandler(HttpStatusCode.OK, Sent);
        var plugin = await CreateAsync(http);

        await plugin.SendAsync(Message(recipient: "@channel", body: new string('x', 5000)));

        using var sent = JsonDocument.Parse(http.Body!);
        sent.RootElement.GetProperty("chat_id").GetString().Should().Be("@channel");
        sent.RootElement.GetProperty("text").GetString().Should().HaveLength(4096);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "{}", "FLOOD")]
    [InlineData(HttpStatusCode.Forbidden, "{}", "http_403")]
    [InlineData(HttpStatusCode.OK, """{"ok":false,"error_code":400}""", "BALE_REJECTED")]
    [InlineData(HttpStatusCode.OK, "<html>", "BALE_REJECTED")]
    public async Task TC_ERR_BALE_003_ProviderFailure_MapsToStableErrorCode(HttpStatusCode status, string body, string code)
    {
        var plugin = await CreateAsync(new StubHandler(status, body));

        var result = await plugin.SendAsync(Message());

        result.Success.Should().BeFalse();
        result.ErrorCode.Should().Be(code);
    }

    [Fact]
    public async Task TC_ERR_BALE_004_NetworkFailure_DoesNotThrow()
    {
        var plugin = await CreateAsync(new StubHandler(new HttpRequestException("down")));

        (await plugin.SendAsync(Message())).ErrorCode.Should().Be("BALE_ERROR");
    }

    [Fact]
    public async Task TC_ERR_BALE_005_MissingTokenOrRecipient_DoesNotCallProvider()
    {
        var http = new StubHandler(HttpStatusCode.OK, Sent);

        (await (await CreateAsync(http, token: "")).SendAsync(Message())).ErrorCode.Should().Be("CONFIG_MISSING");
        (await (await CreateAsync(http)).SendAsync(Message(recipient: " "))).ErrorCode.Should().Be("INVALID_RECIPIENT");
        http.Url.Should().BeNull();
    }

    private static async Task<BalePlugin> CreateAsync(StubHandler handler, string token = "1:test")
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(BalePlugin.HttpClientName)).Returns(() => new HttpClient(handler, disposeHandler: false));
        var services = new Mock<IServiceProvider>();
        services.Setup(s => s.GetService(typeof(IHttpClientFactory))).Returns(factory.Object);
        var context = new Mock<IPluginContext>();
        context.SetupGet(c => c.Services).Returns(services.Object);
        context.SetupGet(c => c.Logger).Returns(NullLogger.Instance);
        context.SetupGet(c => c.Configuration).Returns(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Plugins:Bale:BotToken"] = token }).Build());

        var plugin = new BalePlugin();
        await plugin.InitializeAsync(context.Object);
        return plugin;
    }

    private static RenderedNotification Message(string recipient = "123", string? subject = null, string body = "Body") => new()
    {
        NotificationId = Guid.NewGuid(),
        Recipient = recipient,
        Subject = subject!,
        Body = body,
        Channel = "bale"
    };

    private sealed class StubHandler(HttpStatusCode status, string response) : HttpMessageHandler
    {
        private readonly Exception? _error;
        public StubHandler(Exception error) : this(HttpStatusCode.OK, "") => _error = error;
        public string? Url { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.AbsoluteUri;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            if (_error is not null)
                throw _error;
            return new HttpResponseMessage(status) { Content = new StringContent(response) };
        }
    }
}
