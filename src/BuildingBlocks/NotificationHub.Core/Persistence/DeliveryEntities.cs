using NotificationHub.Abstractions.Models;

namespace NotificationHub.Core.Persistence;

public sealed class NotificationStatusEntity
{
    public Guid Id { get; set; }
    public string Channel { get; set; } = "";
    public string Recipient { get; set; } = "";
    public DeliveryStatus Status { get; set; }
    public string? ProviderId { get; set; }
    public string? ProviderMessageId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ScheduledAt { get; set; }
    public string? TenantId { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? CollapseKey { get; set; }
    public string? CorrelationId { get; set; }
    public string? Category { get; set; }
    public string? PayloadJson { get; set; }
    public decimal? Cost { get; set; }

    public NotificationStatus ToModel() => new()
    {
        NotificationId = Id,
        Channel = Channel,
        Recipient = Recipient,
        Status = Status,
        ProviderId = ProviderId,
        ProviderMessageId = ProviderMessageId,
        ErrorCode = ErrorCode,
        ErrorMessage = ErrorMessage,
        AttemptCount = AttemptCount,
        CreatedAt = CreatedAt,
        UpdatedAt = UpdatedAt,
        ScheduledAt = ScheduledAt,
        TenantId = TenantId,
        IdempotencyKey = IdempotencyKey,
        CollapseKey = CollapseKey,
        CorrelationId = CorrelationId,
        Category = Category
    };
}

public sealed class InAppMessageEntity
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string? TenantId { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsRead { get; set; }
    public bool IsArchived { get; set; }
    public Guid? NotificationId { get; set; }
    public string? Category { get; set; }
    public string? ActionUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class EngagementEventEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? NotificationId { get; set; }
    public string? TenantId { get; set; }
    public string EventType { get; set; } = "";
    public string? Recipient { get; set; }
    public string? Channel { get; set; }
    public string? Url { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public string? ProviderId { get; set; }
    public string? MetadataJson { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
