using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.Services;
using RoutingService.Domain.ValueObjects;
using RoutingService.Infrastructure.Engines.Models;

namespace RoutingService.Infrastructure.Engines;

public class OsrmClient : IRoutingEngine
{
    private readonly IOsrmApi _api;
    private readonly ILogger<OsrmClient> _logger;

    public string EngineName => "OSRM";

    public IEnumerable<TransportMode> SupportedModes => new[]
    {
        TransportMode.Car,
        TransportMode.Bike,
        TransportMode.Walk
    };

    public OsrmClient(
        IOsrmApi api,
        ILogger<OsrmClient> logger)
    {
        _api = api;
        _logger = logger;
    }

    public bool CanHandle(Journey journey)
    {
        return journey.AllowedModes.Any(m => SupportedModes.Contains(m));
    }

    public async Task<IEnumerable<Itinerary>> CalculateRoutesAsync(
        Journey journey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Calculating routes with OSRM from ({FromLat},{FromLon}) to ({ToLat},{ToLon})",
                journey.Origin.Latitude, journey.Origin.Longitude,
                journey.Destination.Latitude, journey.Destination.Longitude);

            var results = new List<Itinerary>();

            // Calculate routes for each supported mode
            foreach (var mode in journey.AllowedModes.Where(m => SupportedModes.Contains(m)))
            {
                var profile = GetOsrmProfile(mode);
                var coordinates = $"{journey.Origin.Longitude},{journey.Origin.Latitude};" +
                                $"{journey.Destination.Longitude},{journey.Destination.Latitude}";

                var response = await _api.RouteAsync(
                    profile,
                    coordinates,
                    steps: true,
                    overview: true,
                    geometries: "polyline",
                    alternatives: true,
                    cancellationToken);

                if (response.Code != "Ok" || !response.Routes.Any())
                {
                    _logger.LogWarning("OSRM returned no routes for mode {Mode}", mode);
                    continue;
                }

                foreach (var osrmRoute in response.Routes.Take(2)) // Limit to 2 alternatives per mode
                {
                    var itinerary = ConvertToItinerary(osrmRoute, journey, mode);
                    results.Add(itinerary);
                }
            }

            _logger.LogInformation("OSRM returned {Count} itineraries", results.Count);

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling OSRM API");
            return Enumerable.Empty<Itinerary>();
        }
    }

    private static string GetOsrmProfile(TransportMode mode)
    {
        return mode switch
        {
            TransportMode.Car => "driving",
            TransportMode.Bike => "cycling",
            TransportMode.Walk => "foot",
            _ => "driving"
        };
    }

    private Itinerary ConvertToItinerary(OsrmRoute osrmRoute, Journey journey, TransportMode mode)
    {
        var duration = (int)osrmRoute.Duration;
        var departureTime = journey.DepartureTime;
        var arrivalTime = departureTime.AddSeconds(duration);

        var itinerary = new Itinerary
        {
            Origin = journey.Origin,
            Destination = journey.Destination,
            DepartureTime = departureTime,
            ArrivalTime = arrivalTime,
            TotalDurationSeconds = duration,
            TotalDistanceMeters = osrmRoute.Distance,
            NumberOfTransfers = 0,
            Profile = journey.Profile,
            Legs = new List<Leg>()
        };

        // OSRM typically returns a single leg for car/bike/walk routes
        if (osrmRoute.Legs.Any())
        {
            var osrmLeg = osrmRoute.Legs.First();
            var leg = ConvertToLeg(osrmLeg, itinerary.Id, mode, journey, departureTime);
            itinerary.Legs.Add(leg);
        }

        return itinerary;
    }

    private Leg ConvertToLeg(
        OsrmLeg osrmLeg,
        Guid itineraryId,
        TransportMode mode,
        Journey journey,
        DateTime startTime)
    {
        var leg = new Leg
        {
            ItineraryId = itineraryId,
            SequenceNumber = 0,
            Mode = mode,
            StartLocation = journey.Origin,
            EndLocation = journey.Destination,
            StartTime = startTime,
            EndTime = startTime.AddSeconds(osrmLeg.Duration),
            DurationSeconds = (int)osrmLeg.Duration,
            DistanceMeters = osrmLeg.Distance
        };

        // Convert OSRM steps
        for (int i = 0; i < osrmLeg.Steps.Count; i++)
        {
            var osrmStep = osrmLeg.Steps[i];
            var step = ConvertToStep(osrmStep, leg.Id, i);
            leg.Steps.Add(step);
        }

        return leg;
    }

    private Step ConvertToStep(OsrmStep osrmStep, Guid legId, int sequenceNumber)
    {
        var maneuver = osrmStep.Maneuver;
        var location = maneuver?.Location ?? new List<double> { 0, 0 };

        // Get end location from next intersection or use current location
        var endLocation = osrmStep.Intersections?.LastOrDefault()?.Location ?? location;

        return new Step
        {
            LegId = legId,
            SequenceNumber = sequenceNumber,
            Instruction = BuildInstruction(osrmStep),
            DistanceMeters = osrmStep.Distance,
            DurationSeconds = (int)osrmStep.Duration,
            StartLocation = new Location
            {
                Latitude = location.Count > 1 ? location[1] : 0,
                Longitude = location.Count > 0 ? location[0] : 0
            },
            EndLocation = new Location
            {
                Latitude = endLocation.Count > 1 ? endLocation[1] : 0,
                Longitude = endLocation.Count > 0 ? endLocation[0] : 0
            },
            EncodedPolyline = osrmStep.Geometry,
            ManeuverType = maneuver?.Type,
            StreetName = osrmStep.Name
        };
    }

    private static string BuildInstruction(OsrmStep step)
    {
        var maneuverType = step.Maneuver?.Type ?? "continue";
        var modifier = step.Maneuver?.Modifier;
        var streetName = !string.IsNullOrEmpty(step.Name) ? step.Name : "the road";
        var distance = $"{step.Distance:F0}m";

        return (maneuverType, modifier) switch
        {
            ("turn", "left") => $"Turn left onto {streetName} for {distance}",
            ("turn", "right") => $"Turn right onto {streetName} for {distance}",
            ("turn", "slight left") => $"Slight left onto {streetName} for {distance}",
            ("turn", "slight right") => $"Slight right onto {streetName} for {distance}",
            ("turn", "sharp left") => $"Sharp left onto {streetName} for {distance}",
            ("turn", "sharp right") => $"Sharp right onto {streetName} for {distance}",
            ("depart", _) => $"Head {GetDirection(step.Maneuver?.BearingAfter ?? 0)} on {streetName} for {distance}",
            ("arrive", _) => $"Arrive at destination on {streetName}",
            ("roundabout", _) => $"Take the roundabout onto {streetName} for {distance}",
            _ => $"Continue on {streetName} for {distance}"
        };
    }

    private static string GetDirection(int bearing)
    {
        return bearing switch
        {
            >= 337 or < 23 => "north",
            >= 23 and < 67 => "northeast",
            >= 67 and < 113 => "east",
            >= 113 and < 157 => "southeast",
            >= 157 and < 203 => "south",
            >= 203 and < 247 => "southwest",
            >= 247 and < 293 => "west",
            >= 293 and < 337 => "northwest",
            _ => "straight"
        };
    }
}
