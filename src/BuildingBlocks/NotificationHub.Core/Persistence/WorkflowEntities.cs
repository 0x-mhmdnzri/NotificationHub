namespace NotificationHub.Core.Persistence;

public sealed class WorkflowDefinitionEntity
{
    public Guid Id { get; set; }
    public string Key { get; set; } = "";
    public string? TenantId { get; set; }
    public bool IsActive { get; set; } = true;
    public string StepsJson { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class WorkflowRunEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkflowId { get; set; }
    public string WorkflowKey { get; set; } = "";
    public string Recipient { get; set; } = "";
    public string? TenantId { get; set; }
    public string Status { get; set; } = "running"; // running | completed | failed | cancelled
    public string? CurrentStepId { get; set; }
    public string DataJson { get; set; } = "{}";
    public DateTimeOffset? ContinueAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? LastError { get; set; }
}

public sealed class WorkflowTimelineEventEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public string EventType { get; set; } = "";
    public string? StepId { get; set; }
    public string? Message { get; set; }
    public string? DataJson { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
