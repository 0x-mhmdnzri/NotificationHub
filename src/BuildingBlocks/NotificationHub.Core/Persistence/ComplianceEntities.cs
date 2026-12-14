namespace NotificationHub.Core.Persistence;

public sealed class AuditEntryEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Action { get; set; } = "";
    public Guid? NotificationId { get; set; }
    public string? TenantId { get; set; }
    public string? Actor { get; set; }
    public string? Details { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ConsentLedgerEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SubjectId { get; set; } = "";
    public string? TenantId { get; set; }
    public string Purpose { get; set; } = "";
    public string? Channel { get; set; }
    public bool Granted { get; set; }
    public string Source { get; set; } = "api";
    public string? Actor { get; set; }
    public string? Evidence { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
