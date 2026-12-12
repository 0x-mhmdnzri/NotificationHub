namespace NotificationHub.Core.Persistence;

public sealed class UserPreferenceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = "";
    public string? TenantId { get; set; }
    public string ChannelOptInJson { get; set; } = "{}";
    public string CategoryOptInJson { get; set; } = "{}";
    public string? PreferredChannel { get; set; }
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
    public string? TimeZoneId { get; set; }
    public int? MaxPerDay { get; set; }
    public string? WeeklyScheduleJson { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class SegmentDefinitionEntity
{
    public Guid Id { get; set; }
    public string Key { get; set; } = "";
    public string? TenantId { get; set; }
    public bool MatchAll { get; set; } = true;
    public string RulesJson { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class TopicEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = "";
    public string? Name { get; set; }
    public string? TenantId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class TopicSubscriberEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TopicKey { get; set; } = "";
    public string SubscriberId { get; set; } = "";
    public string? TenantId { get; set; }
    public string? Channel { get; set; }
    public string? Address { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class DeviceTokenEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = "";
    public string? TenantId { get; set; }
    public string Platform { get; set; } = "";
    public string Token { get; set; } = "";
    public string? Locale { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
