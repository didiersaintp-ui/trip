using BookingService.Application.Commands;
using FluentValidation;

namespace BookingService.Application.Validators;

public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");

        RuleFor(x => x.RouteId)
            .NotEmpty().WithMessage("Route ID is required");

        RuleFor(x => x.Origin)
            .NotEmpty().WithMessage("Origin is required")
            .MaximumLength(200).WithMessage("Origin must not exceed 200 characters");

        RuleFor(x => x.Destination)
            .NotEmpty().WithMessage("Destination is required")
            .MaximumLength(200).WithMessage("Destination must not exceed 200 characters");

        RuleFor(x => x.DepartureTime)
            .GreaterThan(DateTime.UtcNow).WithMessage("Departure time must be in the future");

        RuleFor(x => x.ArrivalTime)
            .GreaterThan(x => x.DepartureTime).WithMessage("Arrival time must be after departure time");

        RuleFor(x => x.TotalPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Total price must be non-negative");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency must be a 3-letter code (e.g., EUR, USD)");

        RuleFor(x => x.RouteDetailsJson)
            .NotEmpty().WithMessage("Route details are required");

        RuleFor(x => x.Passengers)
            .NotEmpty().WithMessage("At least one passenger is required")
            .Must(p => p.Count <= 9).WithMessage("Maximum 9 passengers per booking");

        RuleForEach(x => x.Passengers).SetValidator(new CreatePassengerDtoValidator());
    }
}

public class CreatePassengerDtoValidator : AbstractValidator<DTOs.CreatePassengerDto>
{
    public CreatePassengerDtoValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required")
            .MaximumLength(100).WithMessage("First name must not exceed 100 characters");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required")
            .MaximumLength(100).WithMessage("Last name must not exceed 100 characters");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format");

        RuleFor(x => x.DateOfBirth)
            .LessThanOrEqualTo(DateTime.Today).WithMessage("Date of birth cannot be in the future");
    }
}
