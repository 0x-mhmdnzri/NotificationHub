using Microsoft.EntityFrameworkCore;
using NotificationHub.Core.Persistence;

namespace NotificationHub.Core.Messaging;

public sealed class EfInbox : IInbox
{
    private readonly NotificationDbContext _db;
    public EfInbox(NotificationDbContext db) => _db = db;

    public Task<bool> ExistsAsync(string messageId, CancellationToken ct = default)
        => _db.InboxMessages.AnyAsync(x => x.MessageId == messageId, ct);

    public async Task<bool> TryMarkProcessedAsync(string messageId, CancellationToken ct = default)
    {
        if (await _db.InboxMessages.FindAsync([messageId], ct) is not null)
            return false;
        _db.InboxMessages.Add(new InboxMessageEntity { MessageId = messageId, ProcessedAt = DateTimeOffset.UtcNow });
        try
        {
            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
