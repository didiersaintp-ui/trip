using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.Services;
using RoutingService.Domain.ValueObjects;
using RoutingService.Infrastructure.Engines.Models;

namespace RoutingService.Infrastructure.Engines;

public class OpenTripPlannerClient : IRoutingEngine
{
    private readonly IOpenTripPlannerApi _api;
    private readonly ILogger<OpenTripPlannerClient> _logger;

    public string EngineName => "OpenTripPlanner";

    public IEnumerable<TransportMode> SupportedModes => new[]
    {
        TransportMode.Walk,
        TransportMode.Bus,
        TransportMode.Tram,
        TransportMode.Metro,
        TransportMode.Train,
        TransportMode.Ferry,
        TransportMode.Bike
    };

    public OpenTripPlannerClient(
        IOpenTripPlannerApi api,
        ILogger<OpenTripPlannerClient> logger)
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
                "Calculating routes with OTP from ({FromLat},{FromLon}) to ({ToLat},{ToLon})",
                journey.Origin.Latitude, journey.Origin.Longitude,
                journey.Destination.Latitude, journey.Destination.Longitude);

            var modes = BuildModeString(journey.AllowedModes);
            var date = journey.DepartureTime.ToString("yyyy-MM-dd");
            var time = journey.DepartureTime.ToString("HH:mm:ss");

            var response = await _api.PlanAsync(
                journey.Origin.Latitude,
                journey.Origin.Longitude,
                journey.Destination.Latitude,
                journey.Destination.Longitude,
                date,
                time,
                modes,
                numItineraries: 5,
                wheelchair: journey.Preferences.AccessibleOnly ? true : null,
                maxWalkDistance: journey.Preferences.MaxWalkDistance.HasValue
                    ? (int)journey.Preferences.MaxWalkDistance.Value
                    : null,
                walkSpeed: journey.Preferences.WalkSpeed / 3.6, // Convert km/h to m/s
                cancellationToken);

            if (response.Error != null)
            {
                _logger.LogWarning("OTP returned error: {Error}", response.Error.Message);
                return Enumerable.Empty<Itinerary>();
            }

            if (response.Plan?.Itineraries == null || !response.Plan.Itineraries.Any())
            {
                _logger.LogWarning("OTP returned no itineraries");
                return Enumerable.Empty<Itinerary>();
            }

            var itineraries = response.Plan.Itineraries
                .Select(otp => ConvertToItinerary(otp, journey))
                .ToList();

            _logger.LogInformation("OTP returned {Count} itineraries", itineraries.Count);

            return itineraries;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling OpenTripPlanner API");
            return Enumerable.Empty<Itinerary>();
        }
    }

    private static string BuildModeString(List<TransportMode> modes)
    {
        var otpModes = modes.Select(m => m switch
        {
            TransportMode.Walk => "WALK",
            TransportMode.Bike => "BICYCLE",
            TransportMode.Bus => "BUS",
            TransportMode.Tram => "TRAM",
            TransportMode.Metro => "SUBWAY",
            TransportMode.Train => "RAIL",
            TransportMode.Ferry => "FERRY",
            _ => null
        }).Where(m => m != null);

        return string.Join(",", otpModes);
    }

    private Itinerary ConvertToItinerary(OtpItinerary otpItinerary, Journey journey)
    {
        var itinerary = new Itinerary
        {
            Origin = journey.Origin,
            Destination = journey.Destination,
            DepartureTime = DateTimeOffset.FromUnixTimeMilliseconds(otpItinerary.StartTime).UtcDateTime,
            ArrivalTime = DateTimeOffset.FromUnixTimeMilliseconds(otpItinerary.EndTime).UtcDateTime,
            TotalDurationSeconds = otpItinerary.Duration,
            TotalDistanceMeters = otpItinerary.Legs.Sum(l => l.Distance),
            NumberOfTransfers = otpItinerary.Transfers,
            Profile = journey.Profile,
            Legs = new List<Leg>()
        };

        for (int i = 0; i < otpItinerary.Legs.Count; i++)
        {
            var otpLeg = otpItinerary.Legs[i];
            var leg = ConvertToLeg(otpLeg, itinerary.Id, i);
            itinerary.Legs.Add(leg);
        }

        // Calculate initial metrics
        itinerary.Metrics.TotalWalkDistanceMeters = itinerary.Legs
            .Where(l => l.Mode == TransportMode.Walk)
            .Sum(l => l.DistanceMeters);

        itinerary.Metrics.TotalWalkDurationSeconds = itinerary.Legs
            .Where(l => l.Mode == TransportMode.Walk)
            .Sum(l => l.DurationSeconds);

        itinerary.Metrics.TotalWaitingTimeSeconds = otpItinerary.WaitingTime;

        return itinerary;
    }

    private Leg ConvertToLeg(OtpLeg otpLeg, Guid itineraryId, int sequenceNumber)
    {
        var mode = ParseMode(otpLeg.Mode);

        var leg = new Leg
        {
            ItineraryId = itineraryId,
            SequenceNumber = sequenceNumber,
            Mode = mode,
            StartLocation = new Location
            {
                Latitude = otpLeg.From?.Lat ?? 0,
                Longitude = otpLeg.From?.Lon ?? 0,
                Name = otpLeg.From?.Name
            },
            EndLocation = new Location
            {
                Latitude = otpLeg.To?.Lat ?? 0,
                Longitude = otpLeg.To?.Lon ?? 0,
                Name = otpLeg.To?.Name
            },
            StartTime = DateTimeOffset.FromUnixTimeMilliseconds(otpLeg.StartTime).UtcDateTime,
            EndTime = DateTimeOffset.FromUnixTimeMilliseconds(otpLeg.EndTime).UtcDateTime,
            DurationSeconds = otpLeg.Duration,
            DistanceMeters = otpLeg.Distance
        };

        // Add transit info if this is public transport
        if (mode.IsPublicTransport() && otpLeg.Route != null)
        {
            leg.Transit = new TransitInfo
            {
                LineName = otpLeg.RouteLongName ?? otpLeg.RouteShortName ?? otpLeg.Route,
                LineShortName = otpLeg.RouteShortName,
                LineColor = otpLeg.RouteColor,
                LineGtfsId = otpLeg.Route,
                DepartureStop = otpLeg.From?.Name ?? "",
                ArrivalStop = otpLeg.To?.Name ?? "",
                DepartureStopGtfsId = otpLeg.From?.StopId,
                ArrivalStopGtfsId = otpLeg.To?.StopId,
                Headsign = otpLeg.Headsign,
                NumberOfStops = otpLeg.IntermediateStops?.Count ?? 0,
                RealtimeDelay = otpLeg.RealTime ? otpLeg.DepartureDelay : null
            };
        }

        // Add steps if available
        if (otpLeg.Steps != null)
        {
            for (int i = 0; i < otpLeg.Steps.Count; i++)
            {
                var otpStep = otpLeg.Steps[i];
                var step = new Step
                {
                    LegId = leg.Id,
                    SequenceNumber = i,
                    Instruction = BuildInstruction(otpStep),
                    DistanceMeters = otpStep.Distance,
                    DurationSeconds = 0, // OTP doesn't provide step duration
                    StartLocation = new Location
                    {
                        Latitude = otpStep.Lat,
                        Longitude = otpStep.Lon
                    },
                    EndLocation = new Location
                    {
                        Latitude = i + 1 < otpLeg.Steps.Count ? otpLeg.Steps[i + 1].Lat : otpLeg.To?.Lat ?? 0,
                        Longitude = i + 1 < otpLeg.Steps.Count ? otpLeg.Steps[i + 1].Lon : otpLeg.To?.Lon ?? 0
                    },
                    StreetName = otpStep.StreetName,
                    ManeuverType = otpStep.RelativeDirection
                };
                leg.Steps.Add(step);
            }
        }

        return leg;
    }

    private static TransportMode ParseMode(string mode)
    {
        return mode.ToUpperInvariant() switch
        {
            "WALK" => TransportMode.Walk,
            "BICYCLE" => TransportMode.Bike,
            "BUS" => TransportMode.Bus,
            "TRAM" => TransportMode.Tram,
            "SUBWAY" => TransportMode.Metro,
            "RAIL" => TransportMode.Train,
            "FERRY" => TransportMode.Ferry,
            _ => TransportMode.Walk
        };
    }

    private static string BuildInstruction(OtpStep step)
    {
        var direction = step.RelativeDirection?.ToLowerInvariant() ?? "continue";
        var street = step.StreetName ?? "the path";
        var distance = $"{step.Distance:F0}m";

        return direction switch
        {
            "left" => $"Turn left onto {street} for {distance}",
            "right" => $"Turn right onto {street} for {distance}",
            "slightlyleft" => $"Slight left onto {street} for {distance}",
            "slightlyright" => $"Slight right onto {street} for {distance}",
            "hardleft" => $"Sharp left onto {street} for {distance}",
            "hardright" => $"Sharp right onto {street} for {distance}",
            "continue" => $"Continue on {street} for {distance}",
            _ => $"Walk {distance} on {street}"
        };
    }
}
