using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NotificationHub.Abstractions.Channels;
using NotificationHub.Abstractions.Models;
using NotificationHub.Abstractions.Plugins;

namespace NotificationHub.Plugins.Chat.Bale;

/// <summary>Bale Bot API sendMessage (plain text; Bale has no parse_mode).</summary>
public sealed class BalePlugin : IChannelPlugin
{
    public const string HttpClientName = "chat-bale";
    private const int MaxTextLength = 4096;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private string? _token;
    private IHttpClientFactory? _httpClientFactory;
    private ILogger? _logger;

    public string Id => "chat-bale";
    public Version Version => new(1, 0, 0);
    public string Name => "Bale Bot API";
    public string Channel => "bale";
    public PluginCapability[] Capabilities => [new("channel", "bale"), new("provider", "bale")];

    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken = default)
    {
        _logger = context.Logger;
        _token = context.Configuration["Plugins:Bale:BotToken"];
        _httpClientFactory = context.Services.GetRequiredService<IHttpClientFactory>();
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<PluginHealth> HealthCheckAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new PluginHealth(!string.IsNullOrWhiteSpace(_token), string.IsNullOrWhiteSpace(_token) ? "Missing BotToken" : "OK"));

    public async Task<DeliveryResult> SendAsync(RenderedNotification notification, CancellationToken cancellationToken = default)
    {
        if (_httpClientFactory is null || string.IsNullOrWhiteSpace(_token))
            return Fail("CONFIG_MISSING", "Bale BotToken not configured");
        if (string.IsNullOrWhiteSpace(notification.Recipient))
            return Fail("INVALID_RECIPIENT", "chat_id required");

        try
        {
            using var http = _httpClientFactory.CreateClient(HttpClientName);
            http.Timeout = Timeout;
            using var response = await http.PostAsJsonAsync(
                $"https://tapi.bale.ai/bot{_token}/sendMessage",
                new { chat_id = ChatId(notification.Recipient), text = BuildText(notification) },
                cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return ReadResult(response.StatusCode, body);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger?.LogError(ex, "Bale send exception");
            return Fail("BALE_ERROR", ex.Message);
        }
    }

    private static object ChatId(string recipient)
        => long.TryParse(recipient, out var id) ? id : recipient;

    private static string BuildText(RenderedNotification notification)
    {
        var text = string.IsNullOrWhiteSpace(notification.Subject)
            ? notification.Body
            : $"{notification.Subject}\n{notification.Body}";
        return Truncate(text, MaxTextLength);
    }

    private DeliveryResult ReadResult(HttpStatusCode status, string body)
    {
        if (status == HttpStatusCode.OK && TryReadMessageId(body, out var messageId))
            return new DeliveryResult { Success = true, ProviderId = Id, ProviderMessageId = messageId };

        _logger?.LogWarning("Bale send failed {Status}: {Body}", status, Truncate(body, 200));
        var errorCode = status switch
        {
            HttpStatusCode.TooManyRequests => "FLOOD",
            HttpStatusCode.OK => "BALE_REJECTED", // 200 with ok=false or an unreadable body
            _ => $"http_{(int)status}"
        };
        return Fail(errorCode, Truncate(body, 300));
    }

    private static bool TryReadMessageId(string body, out string? messageId)
    {
        messageId = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True
                && root.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
                && result.TryGetProperty("message_id", out var id))
                messageId = id.GetRawText();
        }
        catch (JsonException)
        {
            // Not a Bale response (e.g. proxy HTML page) — treated as rejected.
        }
        return messageId is not null;
    }

    private static string Truncate(string text, int max) => text.Length > max ? text[..max] : text;

    private DeliveryResult Fail(string code, string message)
        => new() { Success = false, ProviderId = Id, ErrorCode = code, ErrorMessage = message };
}
