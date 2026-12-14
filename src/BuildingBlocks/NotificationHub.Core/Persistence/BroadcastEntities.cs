namespace NotificationHub.Core.Persistence;

public sealed class BroadcastCampaignEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? TenantId { get; set; }
    public int Status { get; set; }
    public string TemplateKey { get; set; } = "";
    public string ChannelsJson { get; set; } = "[]";
    public string? DataJson { get; set; }
    public DateTimeOffset? ScheduledAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
}

public sealed class BroadcastRecipientEntity
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public string Address { get; set; } = "";
    public string Channel { get; set; } = "";
    public int Status { get; set; }
    public int Attempts { get; set; }
    public Guid? NotificationId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    /// <summary>Idempotency fingerprint CampaignId+Address+Channel.</summary>
    public string ContentHash { get; set; } = "";
}
