using Microsoft.EntityFrameworkCore;
using NotificationHub.Abstractions.Models;

namespace NotificationHub.Core.Persistence;

public sealed class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options) { }

    public DbSet<NotificationStatusEntity> NotificationStatuses => Set<NotificationStatusEntity>();
    public DbSet<UserPreferenceEntity> UserPreferences => Set<UserPreferenceEntity>();
    public DbSet<AuditEntryEntity> AuditEntries => Set<AuditEntryEntity>();
    public DbSet<WebhookSubscriptionEntity> WebhookSubscriptions => Set<WebhookSubscriptionEntity>();
    public DbSet<WorkflowDefinitionEntity> Workflows => Set<WorkflowDefinitionEntity>();
    public DbSet<WorkflowRunEntity> WorkflowRuns => Set<WorkflowRunEntity>();
    public DbSet<WorkflowTimelineEventEntity> WorkflowTimelineEvents => Set<WorkflowTimelineEventEntity>();
    public DbSet<SegmentDefinitionEntity> Segments => Set<SegmentDefinitionEntity>();
    public DbSet<InAppMessageEntity> InAppMessages => Set<InAppMessageEntity>();
    public DbSet<TemplateEntity> Templates => Set<TemplateEntity>();
    public DbSet<ApiKeyEntity> ApiKeys => Set<ApiKeyEntity>();
    public DbSet<ConsentLedgerEntity> ConsentLedger => Set<ConsentLedgerEntity>();
    public DbSet<EngagementEventEntity> EngagementEvents => Set<EngagementEventEntity>();
    public DbSet<BroadcastCampaignEntity> BroadcastCampaigns => Set<BroadcastCampaignEntity>();
    public DbSet<BroadcastRecipientEntity> BroadcastRecipients => Set<BroadcastRecipientEntity>();
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
    public DbSet<InboxMessageEntity> InboxMessages => Set<InboxMessageEntity>();
    public DbSet<DigestPolicyEntity> DigestPolicies => Set<DigestPolicyEntity>();
    public DbSet<DigestBufferEntity> DigestBuffers => Set<DigestBufferEntity>();
    public DbSet<ThrottlePolicyEntity> ThrottlePolicies => Set<ThrottlePolicyEntity>();
    public DbSet<ThrottleCounterEntity> ThrottleCounters => Set<ThrottleCounterEntity>();
    public DbSet<TopicEntity> Topics => Set<TopicEntity>();
    public DbSet<TopicSubscriberEntity> TopicSubscribers => Set<TopicSubscriberEntity>();
    public DbSet<DeviceTokenEntity> DeviceTokens => Set<DeviceTokenEntity>();
    public DbSet<NotificationHub.Core.Layouts.LayoutEntity> Layouts => Set<NotificationHub.Core.Layouts.LayoutEntity>();
    public DbSet<NotificationHub.Core.Layouts.PartialEntity> Partials => Set<NotificationHub.Core.Layouts.PartialEntity>();
    public DbSet<NotificationHub.Core.Cdp.CdpProfileEntity> CdpProfiles => Set<NotificationHub.Core.Cdp.CdpProfileEntity>();
    public DbSet<NotificationHub.Core.Cdp.CdpEventEntity> CdpEvents => Set<NotificationHub.Core.Cdp.CdpEventEntity>();
    public DbSet<NotificationHub.Core.I18n.LocalizationEntryEntity> LocalizationEntries => Set<NotificationHub.Core.I18n.LocalizationEntryEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var n = modelBuilder.Entity<NotificationStatusEntity>();
        n.ToTable("notification_statuses");
        n.HasKey(x => x.Id);
        n.Property(x => x.Channel).HasMaxLength(64).IsRequired();
        n.Property(x => x.Recipient).HasMaxLength(512).IsRequired();
        n.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        n.Property(x => x.ProviderId).HasMaxLength(64);
        n.Property(x => x.ProviderMessageId).HasMaxLength(256);
        n.Property(x => x.ErrorCode).HasMaxLength(128);
        n.Property(x => x.ErrorMessage).HasMaxLength(2000);
        n.Property(x => x.TenantId).HasMaxLength(128);
        n.Property(x => x.IdempotencyKey).HasMaxLength(256);
        n.Property(x => x.CorrelationId).HasMaxLength(128);
        n.Property(x => x.Category).HasMaxLength(128);
        n.Property(x => x.Cost).HasPrecision(18, 6);
        n.HasIndex(x => x.IdempotencyKey);
        n.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
        n.HasIndex(x => x.Status);
        n.HasIndex(x => x.ScheduledAt);
        n.HasIndex(x => x.CreatedAt);
        n.HasIndex(x => x.ProviderId);

        var p = modelBuilder.Entity<UserPreferenceEntity>();
        p.ToTable("user_preferences");
        p.HasKey(x => x.Id);
        p.Property(x => x.UserId).HasMaxLength(256).IsRequired();
        p.Property(x => x.TenantId).HasMaxLength(128);
        p.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();

        var a = modelBuilder.Entity<AuditEntryEntity>();
        a.ToTable("audit_entries");
        a.HasKey(x => x.Id);
        a.Property(x => x.Action).HasMaxLength(64).IsRequired();
        a.HasIndex(x => x.NotificationId);
        a.HasIndex(x => x.CreatedAt);

        var w = modelBuilder.Entity<WebhookSubscriptionEntity>();
        w.ToTable("webhook_subscriptions");
        w.HasKey(x => x.Id);
        w.Property(x => x.Url).HasMaxLength(2048).IsRequired();
        w.HasIndex(x => x.TenantId);

        var wf = modelBuilder.Entity<WorkflowDefinitionEntity>();
        wf.ToTable("workflows");
        wf.HasKey(x => x.Id);
        wf.Property(x => x.Key).HasMaxLength(128).IsRequired();
        wf.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();

        var wr = modelBuilder.Entity<WorkflowRunEntity>();
        wr.ToTable("workflow_runs");
        wr.HasKey(x => x.Id);
        wr.Property(x => x.WorkflowKey).HasMaxLength(128);
        wr.Property(x => x.Recipient).HasMaxLength(512);
        wr.Property(x => x.Status).HasMaxLength(32);
        wr.HasIndex(x => x.Status);
        wr.Property(x => x.LastError).HasMaxLength(2000);
        wr.HasIndex(x => x.ContinueAt);

        var wte = modelBuilder.Entity<WorkflowTimelineEventEntity>();
        wte.ToTable("workflow_timeline_events");
        wte.HasKey(x => x.Id);
        wte.Property(x => x.EventType).HasMaxLength(64).IsRequired();
        wte.Property(x => x.StepId).HasMaxLength(128);
        wte.Property(x => x.Message).HasMaxLength(2000);
        wte.HasIndex(x => x.RunId);
        wte.HasIndex(x => x.OccurredAt);

        var s = modelBuilder.Entity<SegmentDefinitionEntity>();
        s.ToTable("segments");
        s.HasKey(x => x.Id);
        s.Property(x => x.Key).HasMaxLength(128).IsRequired();
        s.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();

        var i = modelBuilder.Entity<InAppMessageEntity>();
        i.ToTable("in_app_messages");
        i.HasKey(x => x.Id);
        i.Property(x => x.UserId).HasMaxLength(256).IsRequired();
        i.Property(x => x.Title).HasMaxLength(512);
        i.HasIndex(x => new { x.UserId, x.IsRead });
        i.HasIndex(x => x.CreatedAt);

        var bc = modelBuilder.Entity<BroadcastCampaignEntity>();
        bc.HasKey(x => x.Id);
        bc.HasIndex(x => new { x.TenantId, x.Status });
        bc.HasIndex(x => x.CreatedAtUtc);

        var br = modelBuilder.Entity<BroadcastRecipientEntity>();
        br.HasKey(x => x.Id);
        br.HasIndex(x => new { x.CampaignId, x.Status, x.CreatedAtUtc });
        br.HasIndex(x => x.ContentHash).IsUnique().HasDatabaseName("IX_BroadcastRecipients_Idempotency");
        br.Property(x => x.Address).HasMaxLength(320);
        br.Property(x => x.Channel).HasMaxLength(64);
        br.Property(x => x.ContentHash).HasMaxLength(128);

        var t = modelBuilder.Entity<TemplateEntity>();
        t.ToTable("templates");
        t.HasKey(x => x.Id);
        t.Property(x => x.Key).HasMaxLength(128).IsRequired();
        t.Property(x => x.Channel).HasMaxLength(64).IsRequired();
        t.Property(x => x.Locale).HasMaxLength(16).IsRequired();
        t.Property(x => x.TenantId).HasMaxLength(128);
        t.Property(x => x.Subject).HasMaxLength(512).IsRequired();
        t.Property(x => x.Body).IsRequired();
        t.HasIndex(x => new { x.TenantId, x.Key, x.Channel, x.Locale }).IsUnique();
        t.HasIndex(x => x.IsActive);

        var ak = modelBuilder.Entity<ApiKeyEntity>();
        ak.ToTable("api_keys");
        ak.HasKey(x => x.Id);
        ak.Property(x => x.Name).HasMaxLength(128).IsRequired();
        ak.Property(x => x.KeyHash).HasMaxLength(128).IsRequired();
        ak.Property(x => x.TenantId).HasMaxLength(128);
        ak.Property(x => x.RolesJson).HasMaxLength(512).IsRequired();
        ak.HasIndex(x => x.KeyHash).IsUnique();
        ak.HasIndex(x => x.TenantId);
        ak.HasIndex(x => x.IsActive);

        var cl = modelBuilder.Entity<ConsentLedgerEntity>();
        cl.ToTable("consent_ledger");
        cl.HasKey(x => x.Id);
        cl.Property(x => x.SubjectId).HasMaxLength(256).IsRequired();
        cl.Property(x => x.TenantId).HasMaxLength(128);
        cl.Property(x => x.Purpose).HasMaxLength(128).IsRequired();
        cl.Property(x => x.Channel).HasMaxLength(64);
        cl.Property(x => x.Source).HasMaxLength(64);
        cl.Property(x => x.Actor).HasMaxLength(256);
        cl.Property(x => x.Evidence).HasMaxLength(2000);
        cl.HasIndex(x => new { x.TenantId, x.SubjectId, x.Purpose, x.Channel, x.OccurredAt });
        cl.HasIndex(x => x.OccurredAt);

        var ee = modelBuilder.Entity<EngagementEventEntity>();
        ee.ToTable("engagement_events");
        ee.HasKey(x => x.Id);
        ee.Property(x => x.EventType).HasMaxLength(32).IsRequired();
        ee.Property(x => x.TenantId).HasMaxLength(128);
        ee.Property(x => x.Recipient).HasMaxLength(512);
        ee.Property(x => x.Channel).HasMaxLength(64);
        ee.Property(x => x.Url).HasMaxLength(2048);
        ee.Property(x => x.UserAgent).HasMaxLength(512);
        ee.Property(x => x.IpAddress).HasMaxLength(64);
        ee.Property(x => x.ProviderId).HasMaxLength(64);
        ee.HasIndex(x => x.NotificationId);
        ee.HasIndex(x => x.EventType);
        ee.HasIndex(x => x.OccurredAt);
        ee.HasIndex(x => new { x.TenantId, x.OccurredAt });

        var ob = modelBuilder.Entity<OutboxMessageEntity>();
        ob.ToTable("outbox_messages");
        ob.HasKey(x => x.Id);
        ob.Property(x => x.Status).HasMaxLength(32).IsRequired();
        ob.Property(x => x.PayloadJson).IsRequired();
        ob.Property(x => x.LastError).HasMaxLength(2000);
        ob.HasIndex(x => x.Status);
        ob.HasIndex(x => x.NextAttemptAt);
        ob.HasIndex(x => x.NotificationId);

        var ib = modelBuilder.Entity<InboxMessageEntity>();
        ib.ToTable("inbox_messages");
        ib.HasKey(x => x.MessageId);
        ib.Property(x => x.MessageId).HasMaxLength(128);
        ib.HasIndex(x => x.ProcessedAt);

        // Phase 1–5 tables (snake_case names match *Schema.EnsureAsync)
        var dp = modelBuilder.Entity<DigestPolicyEntity>();
        dp.ToTable("digest_policies");
        dp.HasKey(x => x.Id);
        dp.HasIndex(x => new { x.Key, x.TenantId }).IsUnique();

        var dbuf = modelBuilder.Entity<DigestBufferEntity>();
        dbuf.ToTable("digest_buffers");
        dbuf.HasKey(x => x.Id);
        dbuf.HasIndex(x => new { x.PolicyKey, x.Recipient, x.FlushedAt });

        var tp = modelBuilder.Entity<ThrottlePolicyEntity>();
        tp.ToTable("throttle_policies");
        tp.HasKey(x => x.Id);
        tp.HasIndex(x => new { x.Key, x.TenantId }).IsUnique();

        var tc = modelBuilder.Entity<ThrottleCounterEntity>();
        tc.ToTable("throttle_counters");
        tc.HasKey(x => x.Id);
        tc.HasIndex(x => new { x.PolicyKey, x.Recipient, x.WindowStart });

        var topic = modelBuilder.Entity<TopicEntity>();
        topic.ToTable("topics");
        topic.HasKey(x => x.Id);
        topic.HasIndex(x => new { x.Key, x.TenantId }).IsUnique();

        var tsub = modelBuilder.Entity<TopicSubscriberEntity>();
        tsub.ToTable("topic_subscribers");
        tsub.HasKey(x => x.Id);
        tsub.HasIndex(x => new { x.TopicKey, x.SubscriberId, x.TenantId });

        var dev = modelBuilder.Entity<DeviceTokenEntity>();
        dev.ToTable("device_tokens");
        dev.HasKey(x => x.Id);
        dev.HasIndex(x => new { x.UserId, x.Platform, x.Token });

        var lay = modelBuilder.Entity<NotificationHub.Core.Layouts.LayoutEntity>();
        lay.ToTable("layouts");
        lay.HasKey(x => x.Id);

        var par = modelBuilder.Entity<NotificationHub.Core.Layouts.PartialEntity>();
        par.ToTable("partials");
        par.HasKey(x => x.Id);

        var cdp = modelBuilder.Entity<NotificationHub.Core.Cdp.CdpProfileEntity>();
        cdp.ToTable("cdp_profiles");
        cdp.HasKey(x => x.Id);
        cdp.HasIndex(x => new { x.UserId, x.TenantId });

        var cdpe = modelBuilder.Entity<NotificationHub.Core.Cdp.CdpEventEntity>();
        cdpe.ToTable("cdp_events");
        cdpe.HasKey(x => x.Id);
        cdpe.HasIndex(x => new { x.UserId, x.EventName });

        var loc = modelBuilder.Entity<NotificationHub.Core.I18n.LocalizationEntryEntity>();
        loc.ToTable("localization_entries");
        loc.HasKey(x => x.Id);
        loc.HasIndex(x => new { x.Key, x.Locale, x.TenantId });

        // Extra columns on existing tables
        n.Property(x => x.CollapseKey).HasMaxLength(256);
        n.HasIndex(x => new { x.Recipient, x.CollapseKey });
        p.Property(x => x.WeeklyScheduleJson);

        // Multi-tenant identity (tables also ensured via IdentitySchema SQL)
        modelBuilder.ApplyIdentityModel();
    }
}
