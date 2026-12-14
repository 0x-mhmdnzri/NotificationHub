using FluentValidation;
using NotificationHub.Core.Validation;

namespace NotificationHub.Application.Features.Notifications.SendSync;

public sealed class SendNotificationSyncValidator : AbstractValidator<SendNotificationSyncCommand>
{
    public SendNotificationSyncValidator()
    {
        RuleFor(x => x.Request).Custom((value, context) =>
        {
            if (value is not null && !RequestValidators.TryValidate(value, out var error))
                context.AddFailure(error);
        });
    }
}
