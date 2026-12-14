using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NotificationHub.Abstractions.Channels;
using NotificationHub.Abstractions.Models;
using NotificationHub.Core.Messaging;
using NotificationHub.Core.Persistence;
using NotificationHub.Core.Queue;
using NotificationHub.Core.Store;
using NotificationHub.Core.Tests.Helpers;

namespace NotificationHub.Core.Tests.Messaging;

public class NotificationBackgroundWorkerTests
{
    [Theory]
    [InlineData(DeliveryStatus.Queued, true, DeliveryStatus.Sent)]
    [InlineData(DeliveryStatus.Queued, false, DeliveryStatus.Failed)]
    [InlineData(DeliveryStatus.DeadLetter, true, DeliveryStatus.Sent)] // redelivery after the provider retries ran out
    public async Task Delivery_EndsWithTheOrchestratorStatus(DeliveryStatus before, bool hasPlugin, DeliveryStatus after)
    {
        await using var db = TestFixtures.CreateDbContext();
        var request = new NotificationRequest { Recipient = "u1", Channel = "inapp", TemplateKey = "welcome" };
        db.NotificationStatuses.Add(new NotificationStatusEntity
        {
            Id = request.Id,
            Channel = "inapp",
            Recipient = "u1",
            Status = before
        });
        await db.SaveChangesAsync();

        var plugin = new Mock<IChannelPlugin>();
        plugin.SetupGet(p => p.Id).Returns("inapp-test");
        plugin.SetupGet(p => p.Channel).Returns("inapp");
        plugin.Setup(p => p.SendAsync(It.IsAny<RenderedNotification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeliveryResult { Success = true, ProviderMessageId = "m1" });

        var queue = new SingleMessageQueue(request);
        await using var services = new ServiceCollection()
            .AddSingleton<INotificationQueue>(queue)
            .AddSingleton<IInbox>(new EfInbox(db))
            .AddSingleton<INotificationStatusStore>(new PostgresNotificationStatusStore(db))
            .AddSingleton(TestFixtures.CreateOrchestrator(db, hasPlugin ? [plugin.Object] : []))
            .BuildServiceProvider();
        using var worker = new NotificationBackgroundWorker(
            services.GetRequiredService<IServiceScopeFactory>(), services, NullLogger<NotificationBackgroundWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30));

        (await new PostgresNotificationStatusStore(db).GetAsync(request.Id))!.Status.Should().Be(after);
    }

    private sealed class SingleMessageQueue(NotificationRequest request) : INotificationQueue
    {
        public ValueTask EnqueueAsync(NotificationRequest r, CancellationToken ct = default) => ValueTask.CompletedTask;

        public async IAsyncEnumerable<NotificationRequest> DequeueAsync([EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.CompletedTask;
            yield return request;
        }
    }
}
