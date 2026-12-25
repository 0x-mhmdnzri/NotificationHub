using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using NotificationHub.Abstractions.Channels;
using NotificationHub.Abstractions.Models;
using NotificationHub.Abstractions.Plugins;

namespace NotificationHub.Plugins.Sms.FarazSms;

public sealed class FarazSmsPlugin : IChannelPlugin
{
    private ILogger? _logger;
    private string? _apiKey;
    private string? _lineNumber;
    private HttpClient? _http;
    private readonly HttpMessageHandler? _handler;

    public FarazSmsPlugin()
    {
    }

    internal FarazSmsPlugin(HttpMessageHandler handler) => _handler = handler;

    public string Id => "sms-farazsms";
    public Version Version => new(1, 0, 0);
    public string Name => "Faraz SMS Provider";
    public string Channel => "sms";
    public PluginCapability[] Capabilities =>
    [
        new("channel", "sms"),
        new("provider", "farazsms"),
        new("region", "ir")
    ];

    public Task InitializeAsync(IPluginContext context, CancellationToken cancellationToken = default)
    {
        _logger = context.Logger;
        _apiKey = context.Configuration["Plugins:FarazSms:ApiKey"];
        _lineNumber = context.Configuration["Plugins:FarazSms:LineNumber"];
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            _http = _handler is null
                ? new HttpClient()
                : new HttpClient(_handler, disposeHandler: false);
            _http.BaseAddress = new Uri("https://api.farazsms.com/");
            _http.Timeout = TimeSpan.FromSeconds(15);
            _http.DefaultRequestHeaders.TryAddWithoutValidation("Api-Key", _apiKey);
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _logger?.LogInformation("Faraz SMS plugin initialized");
        }
        else
        {
            _logger?.LogWarning("Faraz SMS ApiKey is missing. Plugin will fail on send.");
        }

        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<PluginHealth> HealthCheckAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new PluginHealth(_http is not null, _http is not null ? "OK" : "Missing Faraz SMS API Key"));

    public async Task<DeliveryResult> SendAsync(RenderedNotification notification, CancellationToken cancellationToken = default)
    {
        if (_http is null)
            return new DeliveryResult { Success = false, ErrorCode = "CONFIG_MISSING", ErrorMessage = "Faraz SMS API Key not configured" };

        if (string.IsNullOrWhiteSpace(_lineNumber))
            return new DeliveryResult { Success = false, ErrorCode = "CONFIG_MISSING", ErrorMessage = "Faraz SMS LineNumber not configured" };

        try
        {
            var payload = new FarazSmsSimpleRequest
            {
                Text = notification.Body,
                Recipients = [notification.Recipient],
                LineNumber = _lineNumber,
                NumberFormat = "english"
            };
            var response = await _http.PostAsJsonAsync("ws/v1/sms/simple", payload, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new DeliveryResult { Success = false, ErrorCode = response.StatusCode.ToString(), ErrorMessage = body };

            var parsed = System.Text.Json.JsonSerializer.Deserialize<FarazSmsResponse>(body);
            var success = string.Equals(parsed?.Status, "success", StringComparison.OrdinalIgnoreCase);
            return new DeliveryResult
            {
                Success = success,
                ProviderMessageId = parsed?.Data?.Id?.ToString(),
                ErrorCode = success ? null : parsed?.Status ?? "PROVIDER_ERROR",
                ErrorMessage = parsed?.Message
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Faraz SMS send failed for {Recipient}", notification.Recipient);
            return new DeliveryResult { Success = false, ErrorCode = "EXCEPTION", ErrorMessage = ex.Message };
        }
    }

    private sealed class FarazSmsSimpleRequest
    {
        [JsonPropertyName("text")] public string Text { get; set; } = "";
        [JsonPropertyName("recipients")] public string[] Recipients { get; set; } = [];
        [JsonPropertyName("line_number")] public string LineNumber { get; set; } = "";
        [JsonPropertyName("number_format")] public string NumberFormat { get; set; } = "english";
    }

    private sealed class FarazSmsResponse
    {
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("message")] public string? Message { get; set; }
        [JsonPropertyName("data")] public FarazSmsData? Data { get; set; }
    }

    private sealed class FarazSmsData
    {
        [JsonPropertyName("id")] public long? Id { get; set; }
    }
}
