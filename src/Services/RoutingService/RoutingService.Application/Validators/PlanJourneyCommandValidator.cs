using FluentValidation;
using RoutingService.Application.Commands;

namespace RoutingService.Application.Validators;

public class PlanJourneyCommandValidator : AbstractValidator<PlanJourneyCommand>
{
    public PlanJourneyCommandValidator()
    {
        RuleFor(x => x.Origin)
            .NotNull()
            .WithMessage("Origin is required");

        RuleFor(x => x.Origin.Latitude)
            .InclusiveBetween(-90, 90)
            .When(x => x.Origin != null)
            .WithMessage("Origin latitude must be between -90 and 90");

        RuleFor(x => x.Origin.Longitude)
            .InclusiveBetween(-180, 180)
            .When(x => x.Origin != null)
            .WithMessage("Origin longitude must be between -180 and 180");

        RuleFor(x => x.Destination)
            .NotNull()
            .WithMessage("Destination is required");

        RuleFor(x => x.Destination.Latitude)
            .InclusiveBetween(-90, 90)
            .When(x => x.Destination != null)
            .WithMessage("Destination latitude must be between -90 and 90");

        RuleFor(x => x.Destination.Longitude)
            .InclusiveBetween(-180, 180)
            .When(x => x.Destination != null)
            .WithMessage("Destination longitude must be between -180 and 180");

        RuleFor(x => x.DepartureTime)
            .Must((command, departureTime) => !departureTime.HasValue || !command.ArrivalTime.HasValue || departureTime < command.ArrivalTime)
            .WithMessage("Departure time must be before arrival time");

        RuleFor(x => x.Profile)
            .NotEmpty()
            .Must(p => new[] { "Fastest", "Cheapest", "Greenest", "Healthiest", "Balanced", "Custom" }.Contains(p))
            .WithMessage("Profile must be one of: Fastest, Cheapest, Greenest, Healthiest, Balanced, Custom");

        RuleFor(x => x.Preferences!.CustomWeights)
            .Must(weights =>
            {
                if (weights == null) return true;
                var sum = weights.Time + weights.Cost + weights.Carbon + weights.Comfort + weights.Calories;
                return Math.Abs(sum - 1.0) < 0.001;
            })
            .When(x => x.Preferences?.CustomWeights != null)
            .WithMessage("Custom weights must sum to 1.0");

        RuleFor(x => x.Preferences!.MaxTransfers)
            .GreaterThanOrEqualTo(0)
            .When(x => x.Preferences?.MaxTransfers.HasValue == true)
            .WithMessage("Max transfers must be >= 0");

        RuleFor(x => x.Preferences!.MaxWalkDistance)
            .GreaterThan(0)
            .When(x => x.Preferences?.MaxWalkDistance.HasValue == true)
            .WithMessage("Max walk distance must be > 0");

        RuleFor(x => x.Preferences!.WalkSpeed)
            .GreaterThan(0)
            .LessThanOrEqualTo(10)
            .When(x => x.Preferences != null)
            .WithMessage("Walk speed must be between 0 and 10 km/h");

        RuleFor(x => x.Preferences!.BikeSpeed)
            .GreaterThan(0)
            .LessThanOrEqualTo(40)
            .When(x => x.Preferences != null)
            .WithMessage("Bike speed must be between 0 and 40 km/h");
    }
}
