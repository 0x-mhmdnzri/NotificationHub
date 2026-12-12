namespace NotificationHub.Core.Persistence;

public sealed class OutboxMessageEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NotificationId { get; set; }
    public string PayloadJson { get; set; } = "";
    public string Status { get; set; } = "pending"; // pending | published | failed
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
}

public sealed class InboxMessageEntity
{
    public string MessageId { get; set; } = ""; // PK - notification id or broker message id
    public DateTimeOffset ProcessedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class WebhookSubscriptionEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Url { get; set; } = "";
    public string? Secret { get; set; }
    public string EventsJson { get; set; } = "[]";
    public string? TenantId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
