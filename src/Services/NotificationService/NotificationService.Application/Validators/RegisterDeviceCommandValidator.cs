using FluentValidation;
using NotificationService.Application.Commands;

namespace NotificationService.Application.Validators;

/// <summary>
/// Validateur pour RegisterDeviceCommand
/// </summary>
public class RegisterDeviceCommandValidator : AbstractValidator<RegisterDeviceCommand>
{
    public RegisterDeviceCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("UserId is required");

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Token is required")
            .MinimumLength(10).WithMessage("Token must be at least 10 characters");

        RuleFor(x => x.Platform)
            .IsInEnum().WithMessage("Invalid platform");

        RuleFor(x => x.Language)
            .NotEmpty()
            .Length(2).WithMessage("Language must be a 2-letter ISO code");
    }
}
