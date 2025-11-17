using FluentValidation;
using PaymentService.Application.Commands;

namespace PaymentService.Application.Validators;

/// <summary>
/// Validator for CreatePaymentIntentCommand
/// </summary>
public class CreatePaymentIntentCommandValidator : AbstractValidator<CreatePaymentIntentCommand>
{
    public CreatePaymentIntentCommandValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty()
            .WithMessage("Booking ID is required");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0");

        RuleFor(x => x.Currency)
            .NotEmpty()
            .WithMessage("Currency is required")
            .Length(3)
            .WithMessage("Currency must be a 3-letter ISO code (e.g., EUR, USD)");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty()
            .WithMessage("Payment method is required")
            .Must(BeValidPaymentMethod)
            .WithMessage("Invalid payment method");

        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .WithMessage("Idempotency key is required");
    }

    private bool BeValidPaymentMethod(string paymentMethod)
    {
        var validMethods = new[] { "Card", "ApplePay", "GooglePay", "Sepa", "Paypal", "Bancontact", "Ideal", "Giropay" };
        return validMethods.Contains(paymentMethod, StringComparer.OrdinalIgnoreCase);
    }
}
