using FluentValidation;
using GeocodingService.Application.Queries;

namespace GeocodingService.Application.Validators;

/// <summary>
/// Validator for AutocompleteQuery
/// </summary>
public class AutocompleteQueryValidator : AbstractValidator<AutocompleteQuery>
{
    public AutocompleteQueryValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty()
            .WithMessage("Query is required for autocomplete")
            .MinimumLength(1)
            .WithMessage("Query must be at least 1 character")
            .MaximumLength(200)
            .WithMessage("Query must not exceed 200 characters");

        RuleFor(x => x.Limit)
            .GreaterThan(0)
            .WithMessage("Limit must be greater than 0")
            .LessThanOrEqualTo(20)
            .WithMessage("Autocomplete limit must not exceed 20 for optimal performance");

        When(x => x.Proximity != null, () =>
        {
            RuleFor(x => x.Proximity!.Latitude)
                .InclusiveBetween(-90, 90)
                .WithMessage("Proximity latitude must be between -90 and 90");

            RuleFor(x => x.Proximity!.Longitude)
                .InclusiveBetween(-180, 180)
                .WithMessage("Proximity longitude must be between -180 and 180");
        });
    }
}
