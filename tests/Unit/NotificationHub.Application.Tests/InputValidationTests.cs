using FluentAssertions;
using Microsoft.Extensions.Options;
using NotificationHub.Abstractions.Models;
using NotificationHub.Application.Features.Notifications.Accept;
using NotificationHub.Application.Features.Notifications.SendSync;
using NotificationHub.Application.Features.Templates.Save;
using NotificationHub.Core.Queue;

namespace NotificationHub.Application.Tests;

public class InputValidationTests
{
    [Theory]
    [InlineData("email", true)]
    [InlineData("telegram", true)]
    [InlineData("Teams", true)]
    [InlineData("voice", false)] // plugin channel without a queue: would stay in the outbox forever
    public void Accept_RequiresADeliveryQueue(string channel, bool valid)
        => Accept(new RabbitMqOptions(), channel).Should().Be(valid);

    [Fact]
    public void Accept_CustomChannel_IsAllowed_WhenConfiguredOrRoutingIsOff()
    {
        Accept(new RabbitMqOptions { Channels = ["voice"] }, "voice").Should().BeTrue();
        Accept(new RabbitMqOptions { ChannelRouting = false }, "voice").Should().BeTrue();
    }

    [Theory]
    [InlineData("welcome", "sms", true)]
    [InlineData("bad key!", "sms", false)]
    [InlineData("welcome", "bad channel!", false)]
    public void SendSync_ChecksKeyAndChannelFormat(string key, string channel, bool valid)
        => new SendNotificationSyncValidator()
            .Validate(new SendNotificationSyncCommand(Request(key, channel), null)).IsValid.Should().Be(valid);

    [Fact]
    public void SaveTemplate_SmsWithoutSubject_IsAllowed_ButOversizedBodyIsNot()
    {
        var template = new TemplateDefinition { Key = "otp", Channel = "sms", Locale = "fa", Subject = "", Body = "{{code}}" };
        var validator = new SaveTemplateValidator();

        validator.Validate(new SaveTemplateCommand(template)).IsValid.Should().BeTrue();
        validator.Validate(new SaveTemplateCommand(template with { Body = new string('x', 200_001) })).IsValid.Should().BeFalse();
    }

    private static bool Accept(RabbitMqOptions options, string channel)
        => new AcceptNotificationValidator(Options.Create(options))
            .Validate(new AcceptNotificationCommand(Request("welcome", channel), null)).IsValid;

    private static NotificationRequest Request(string key, string channel)
        => new() { Recipient = "r", Channel = channel, TemplateKey = key };
}
