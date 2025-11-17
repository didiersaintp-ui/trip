using FluentValidation;
using NotificationService.Application.Commands;

namespace NotificationService.Application.Validators;

/// <summary>
/// Validateur pour SendNotificationCommand
/// </summary>
public class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(100).WithMessage("Title cannot exceed 100 characters");

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Body is required")
            .MaximumLength(500).WithMessage("Body cannot exceed 500 characters");

        RuleFor(x => x.Language)
            .NotEmpty()
            .Length(2).WithMessage("Language must be a 2-letter ISO code");

        When(x => x.ExpiresAt.HasValue, () =>
        {
            RuleFor(x => x.ExpiresAt)
                .Must(date => date > DateTime.UtcNow)
                .WithMessage("ExpiresAt must be in the future");
        });
    }
}
