using FluentAssertions;
using NotificationHub.Core.Queue;

namespace NotificationHub.Core.Tests.Messaging;

public class ConsumeQueuesTests
{
    [Fact]
    public void ConsumeChannel_AcceptsOneChannelOrAList()
    {
        Queues("email").Should().Equal("notifications.email", "notifications.email.critical");
        Queues("telegram, slack").Should().Equal(
            "notifications.telegram", "notifications.telegram.critical",
            "notifications.slack", "notifications.slack.critical");
    }

    [Theory]
    [InlineData("telegram")]
    [InlineData("slack")]
    [InlineData("whatsapp")]
    [InlineData("discord")]
    [InlineData("teams")]
    [InlineData("bale")]
    public void Monolith_ConsumesEveryChatChannel(string channel)
        => Queues(null).Should().Contain([$"notifications.{channel}", $"notifications.{channel}.critical"]);

    private static IReadOnlyList<string> Queues(string? consumeChannel)
        => RabbitMqNotificationQueue.ResolveConsumeQueues(new RabbitMqOptions { ConsumeChannel = consumeChannel });
}
