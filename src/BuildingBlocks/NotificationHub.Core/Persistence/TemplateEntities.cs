namespace NotificationHub.Core.Persistence;

public sealed class TemplateEntity
{
    public Guid Id { get; set; }
    public string Key { get; set; } = "";
    public string Channel { get; set; } = "";
    public string Locale { get; set; } = "en";
    public string? TenantId { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public string? HtmlBody { get; set; }
    public int Version { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
