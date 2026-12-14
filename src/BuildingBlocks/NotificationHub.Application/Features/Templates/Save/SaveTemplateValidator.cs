using FluentValidation;
using NotificationHub.Core.Validation;

namespace NotificationHub.Application.Features.Templates.Save;

public sealed class SaveTemplateValidator : AbstractValidator<SaveTemplateCommand>
{
    public SaveTemplateValidator()
    {
        RuleFor(x => x.Template.Key).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Template.Channel).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Template.Body).NotEmpty();
        RuleFor(x => x.Template.Locale).NotEmpty().MaximumLength(16);
        RuleFor(x => x.Template).Custom((value, context) =>
        {
            if (value is not null && !RequestValidators.TryValidate(value, out var error))
                context.AddFailure(error);
        });
    }
}
