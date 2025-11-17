using FluentValidation;
using GeocodingService.Application.Queries;

namespace GeocodingService.Application.Validators;

/// <summary>
/// Validator for SearchNearbyPlacesQuery
/// </summary>
public class SearchNearbyPlacesQueryValidator : AbstractValidator<SearchNearbyPlacesQuery>
{
    private static readonly HashSet<string> ValidCategories = new()
    {
        "bus_stop", "train_station", "subway_station", "metro_station",
        "tram_stop", "parking", "bike_sharing", "restaurant", "cafe",
        "hotel", "hospital", "pharmacy", "atm", "bank", "supermarket",
        "gas_station", "charging_station", "taxi_stand", "airport"
    };

    public SearchNearbyPlacesQueryValidator()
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

        RuleFor(x => x.RadiusMeters)
            .GreaterThan(0)
            .WithMessage("Radius must be greater than 0")
            .LessThanOrEqualTo(50000)
            .WithMessage("Radius must not exceed 50,000 meters (50 km)");

        RuleFor(x => x.Category)
            .Must(category => category == null || ValidCategories.Contains(category.ToLower()))
            .When(x => !string.IsNullOrWhiteSpace(x.Category))
            .WithMessage($"Category must be one of: {string.Join(", ", ValidCategories)}");

        RuleFor(x => x.Limit)
            .GreaterThan(0)
            .WithMessage("Limit must be greater than 0")
            .LessThanOrEqualTo(100)
            .WithMessage("Limit must not exceed 100");
    }
}
