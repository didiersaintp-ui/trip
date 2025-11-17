using FluentValidation;
using GeocodingService.Application.Queries;

namespace GeocodingService.Application.Validators;

public class SearchAddressQueryValidator : AbstractValidator<SearchAddressQuery>
{
    public SearchAddressQueryValidator()
    {
        RuleFor(x => x.Query)
            .NotEmpty()
            .WithMessage("Query cannot be empty")
            .MinimumLength(2)
            .WithMessage("Query must be at least 2 characters long")
            .MaximumLength(500)
            .WithMessage("Query cannot exceed 500 characters");

        RuleFor(x => x.Limit)
            .GreaterThan(0)
            .WithMessage("Limit must be greater than 0")
            .LessThanOrEqualTo(50)
            .WithMessage("Limit cannot exceed 50");

        When(x => x.BoundingBox != null, () =>
        {
            RuleFor(x => x.BoundingBox!.MinLatitude)
                .GreaterThanOrEqualTo(-90)
                .LessThanOrEqualTo(90);

            RuleFor(x => x.BoundingBox!.MaxLatitude)
                .GreaterThanOrEqualTo(-90)
                .LessThanOrEqualTo(90)
                .GreaterThan(x => x.BoundingBox!.MinLatitude);

            RuleFor(x => x.BoundingBox!.MinLongitude)
                .GreaterThanOrEqualTo(-180)
                .LessThanOrEqualTo(180);

            RuleFor(x => x.BoundingBox!.MaxLongitude)
                .GreaterThanOrEqualTo(-180)
                .LessThanOrEqualTo(180)
                .GreaterThan(x => x.BoundingBox!.MinLongitude);
        });
    }
}
