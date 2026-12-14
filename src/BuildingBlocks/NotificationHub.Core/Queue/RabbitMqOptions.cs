namespace NotificationHub.Core.Queue;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMQ";
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";

    /// <summary>Legacy single queue (used when ChannelRouting is false).</summary>
    public string QueueName { get; set; } = "notifications";
    public string ExchangeName { get; set; } = "notifications.exchange";
    public string RoutingKey { get; set; } = "notification.send";
    public string DeadLetterExchange { get; set; } = "notifications.dlx";
    public string DeadLetterQueue { get; set; } = "notifications.dlq";
    public string DeadLetterRoutingKey { get; set; } = "notification.dead";
    public string RetryExchangeName { get; set; } = "notifications.retry";

    /// <summary>
    /// When true, declare and route to per-channel work queues (email/sms/push/...).
    /// Aspire channel workers set <see cref="ConsumeChannel"/> to one of these.
    /// </summary>
    public bool ChannelRouting { get; set; } = true;

    /// <summary>Channels that get dedicated queues when ChannelRouting is enabled.</summary>
    public string[] Channels { get; set; } = ["email", "sms", "push", "inapp", "chat", "bale", "telegram", "slack", "whatsapp", "discord", "teams"];

    /// <summary>
    /// When set (e.g. "email" or "telegram,slack"), this process only consumes those channels' queues.
    /// Null = consume every channel queue, or the legacy queue when ChannelRouting is false.
    /// </summary>
    public string? ConsumeChannel { get; set; }

    public int[] RetryDelaySeconds { get; set; } = [5, 15, 30, 60, 120];
    public ushort PrefetchCount { get; set; } = 32;

    /// <summary>
    /// Application-level concurrent processors (SemaphoreSlim). Distinct from PrefetchCount (RabbitMQ QoS).
    /// I/O-bound notification delivery: default 8. Keep ≤ PrefetchCount so in-flight work stays in RabbitMQ when saturated.
    /// </summary>
    public int WorkerMaxConcurrency { get; set; } = 16;

    /// <summary>
    /// When true, route by hash(TenantId) % TenantPartitionCount so ordering is preserved per tenant
    /// while different tenants process in parallel (partitioned competing consumers).
    /// </summary>
    public bool PartitionByTenant { get; set; } = false;
    public int TenantPartitionCount { get; set; } = 8;

    /// <summary>
    /// When true, Critical priority messages route to dedicated queues (*.critical)
    /// so they are not starved by bulk notification traffic.
    /// </summary>
    public bool PriorityRouting { get; set; } = true;

    /// <summary>
    /// When true with PriorityRouting, this process only consumes *.critical queues
    /// (dedicated critical delivery workers with higher concurrency).
    /// </summary>
    public bool ConsumeCriticalOnly { get; set; } = false;
    /// <summary>
    /// When true with PriorityRouting, skip *.critical queues (standard workers only).
    /// Mutually exclusive with ConsumeCriticalOnly.
    /// </summary>
    public bool ConsumeNonCriticalOnly { get; set; } = false;

    /// <summary>Topic exchange for integration events (downstream analytics, webhooks bridge, other services).</summary>
    public string EventsExchangeName { get; set; } = "notification.events";
    /// <summary>When true, declare events exchange and publish integration payloads.</summary>
    public bool PublishIntegrationEvents { get; set; } = true;

    /// <summary>
    /// Bounded hand-off buffer between consumer callback and worker pool. Default = PrefetchCount * 2.
    /// Prevents moving the queue into process memory (anti-pattern).
    /// </summary>
    public int ConsumerBufferCapacity { get; set; } = 0;
    public int MaxRedeliveryCount { get; set; } = 5;
    public bool PublisherConfirms { get; set; } = true;
    public int PublisherConfirmTimeoutSeconds { get; set; } = 10;
}
