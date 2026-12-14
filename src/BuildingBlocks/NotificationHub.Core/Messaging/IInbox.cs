namespace NotificationHub.Core.Messaging;

public interface IInbox
{
    Task<bool> ExistsAsync(string messageId, CancellationToken ct = default);
    Task<bool> TryMarkProcessedAsync(string messageId, CancellationToken ct = default);
}
