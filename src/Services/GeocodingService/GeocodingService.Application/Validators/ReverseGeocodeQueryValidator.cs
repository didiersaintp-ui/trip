using FluentValidation;
using GeocodingService.Application.Queries;

namespace GeocodingService.Application.Validators;

public class ReverseGeocodeQueryValidator : AbstractValidator<ReverseGeocodeQuery>
{
    public ReverseGeocodeQueryValidator()
    {
        RuleFor(x => x.Latitude)
            .GreaterThanOrEqualTo(-90)
            .WithMessage("Latitude must be between -90 and 90")
            .LessThanOrEqualTo(90)
            .WithMessage("Latitude must be between -90 and 90");

        RuleFor(x => x.Longitude)
            .GreaterThanOrEqualTo(-180)
            .WithMessage("Longitude must be between -180 and 180")
            .LessThanOrEqualTo(180)
            .WithMessage("Longitude must be between -180 and 180");
    }
}
