using FluentValidation;
using GeocodingService.Application.Queries;

namespace GeocodingService.Application.Validators;

/// <summary>
/// Validator for ReverseGeocodeQuery with GPS coordinate validation
/// </summary>
public class ReverseGeocodeQueryValidator : AbstractValidator<ReverseGeocodeQuery>
{
    public ReverseGeocodeQueryValidator()
    {
        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90)
            .WithMessage("Latitude must be between -90 and 90 degrees");

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180)
            .WithMessage("Longitude must be between -180 and 180 degrees");

        // Check for (0,0) coordinates - common error
        RuleFor(x => x)
            .Must(query => !(Math.Abs(query.Latitude) < 0.001 && Math.Abs(query.Longitude) < 0.001))
            .WithMessage("Coordinates (0,0) are likely invalid - please provide actual coordinates");
    }
}
