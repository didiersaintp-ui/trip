using FluentValidation;
using GeocodingService.Application.Queries;

namespace GeocodingService.Application.Validators;

public class AutocompleteQueryValidator : AbstractValidator<AutocompleteQuery>
{
    public AutocompleteQueryValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty()
            .WithMessage("Query cannot be empty")
            .MinimumLength(1)
            .WithMessage("Query must be at least 1 character long")
            .MaximumLength(200)
            .WithMessage("Query cannot exceed 200 characters");

        RuleFor(x => x.Limit)
            .GreaterThan(0)
            .WithMessage("Limit must be greater than 0")
            .LessThanOrEqualTo(20)
            .WithMessage("Limit cannot exceed 20 for autocomplete");

        When(x => x.Proximity != null, () =>
        {
            RuleFor(x => x.Proximity!.Latitude)
                .GreaterThanOrEqualTo(-90)
                .LessThanOrEqualTo(90);

            RuleFor(x => x.Proximity!.Longitude)
                .GreaterThanOrEqualTo(-180)
                .LessThanOrEqualTo(180);
        });
    }
}
