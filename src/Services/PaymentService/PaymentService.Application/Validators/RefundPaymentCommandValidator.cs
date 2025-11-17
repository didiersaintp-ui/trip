using FluentValidation;
using PaymentService.Application.Commands;

namespace PaymentService.Application.Validators;

/// <summary>
/// Validator for RefundPaymentCommand
/// </summary>
public class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId)
            .NotEmpty()
            .WithMessage("Payment ID is required");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Refund amount must be greater than 0");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Refund reason is required")
            .Must(BeValidRefundReason)
            .WithMessage("Invalid refund reason");

        RuleFor(x => x.InitiatedBy)
            .NotEmpty()
            .WithMessage("Initiator user ID is required");
    }

    private bool BeValidRefundReason(string reason)
    {
        var validReasons = new[] { "Duplicate", "Fraudulent", "RequestedByCustomer", "ServiceCancelled", "ServiceNotProvided", "Other" };
        return validReasons.Contains(reason, StringComparer.OrdinalIgnoreCase);
    }
}
