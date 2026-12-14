using FluentValidation;
using Microsoft.Extensions.Options;
using NotificationHub.Abstractions.Models;
using NotificationHub.Core.Queue;
using NotificationHub.Core.Validation;

namespace NotificationHub.Application.Features.Notifications.Accept;

public sealed class AcceptNotificationValidator : AbstractValidator<AcceptNotificationCommand>
{
    public AcceptNotificationValidator(IOptions<RabbitMqOptions> queueOptions)
    {
        RuleFor(x => x.Request).NotNull();
        RuleFor(x => x.Request.Recipient).NotEmpty().MaximumLength(320);
        RuleFor(x => x.Request.TemplateKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Request)
            .Must(r => !string.IsNullOrWhiteSpace(r.Channel) || r.Channels is { Length: > 0 })
            .WithMessage("Channel or Channels is required.");
        RuleFor(x => x.Request)
            .Must(r => HasQueue(queueOptions.Value, r))
            .WithMessage("Channel has no delivery queue. Add it to RabbitMQ:Channels.");
        RuleFor(x => x.Request).Custom((value, context) =>
        {
            if (value is not null && !RequestValidators.TryValidate(value, out var error))
                context.AddFailure(error);
        });
    }

    /// <summary>Without a queue the broker returns the message and the outbox retries it forever.</summary>
    private static bool HasQueue(RabbitMqOptions options, NotificationRequest request)
    {
        var channel = string.IsNullOrWhiteSpace(request.Channel) ? request.Channels?.FirstOrDefault() : request.Channel;
        return !options.ChannelRouting
            || string.IsNullOrWhiteSpace(channel)
            || options.Channels.Contains(RabbitMqNotificationQueue.NormalizeChannel(channel), StringComparer.OrdinalIgnoreCase);
    }
}
