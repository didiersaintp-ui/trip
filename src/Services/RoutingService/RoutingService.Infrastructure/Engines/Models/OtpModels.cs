using System.Text.Json.Serialization;

namespace RoutingService.Infrastructure.Engines.Models;

public class OtpPlanResponse
{
    [JsonPropertyName("plan")]
    public OtpPlan? Plan { get; set; }

    [JsonPropertyName("error")]
    public OtpError? Error { get; set; }
}

public class OtpPlan
{
    [JsonPropertyName("date")]
    public long Date { get; set; }

    [JsonPropertyName("from")]
    public OtpPlace? From { get; set; }

    [JsonPropertyName("to")]
    public OtpPlace? To { get; set; }

    [JsonPropertyName("itineraries")]
    public List<OtpItinerary> Itineraries { get; set; } = new();
}

public class OtpItinerary
{
    [JsonPropertyName("duration")]
    public int Duration { get; set; }

    [JsonPropertyName("startTime")]
    public long StartTime { get; set; }

    [JsonPropertyName("endTime")]
    public long EndTime { get; set; }

    [JsonPropertyName("walkTime")]
    public int WalkTime { get; set; }

    [JsonPropertyName("transitTime")]
    public int TransitTime { get; set; }

    [JsonPropertyName("waitingTime")]
    public int WaitingTime { get; set; }

    [JsonPropertyName("walkDistance")]
    public double WalkDistance { get; set; }

    [JsonPropertyName("transfers")]
    public int Transfers { get; set; }

    [JsonPropertyName("legs")]
    public List<OtpLeg> Legs { get; set; } = new();
}

public class OtpLeg
{
    [JsonPropertyName("startTime")]
    public long StartTime { get; set; }

    [JsonPropertyName("endTime")]
    public long EndTime { get; set; }

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = string.Empty;

    [JsonPropertyName("duration")]
    public int Duration { get; set; }

    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("from")]
    public OtpPlace? From { get; set; }

    [JsonPropertyName("to")]
    public OtpPlace? To { get; set; }

    [JsonPropertyName("route")]
    public string? Route { get; set; }

    [JsonPropertyName("routeShortName")]
    public string? RouteShortName { get; set; }

    [JsonPropertyName("routeLongName")]
    public string? RouteLongName { get; set; }

    [JsonPropertyName("routeColor")]
    public string? RouteColor { get; set; }

    [JsonPropertyName("headsign")]
    public string? Headsign { get; set; }

    [JsonPropertyName("agencyId")]
    public string? AgencyId { get; set; }

    [JsonPropertyName("tripId")]
    public string? TripId { get; set; }

    [JsonPropertyName("legGeometry")]
    public OtpGeometry? LegGeometry { get; set; }

    [JsonPropertyName("steps")]
    public List<OtpStep>? Steps { get; set; }

    [JsonPropertyName("intermediateStops")]
    public List<OtpPlace>? IntermediateStops { get; set; }

    [JsonPropertyName("realTime")]
    public bool RealTime { get; set; }

    [JsonPropertyName("departureDelay")]
    public int DepartureDelay { get; set; }

    [JsonPropertyName("arrivalDelay")]
    public int ArrivalDelay { get; set; }
}

public class OtpPlace
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("lat")]
    public double Lat { get; set; }

    [JsonPropertyName("lon")]
    public double Lon { get; set; }

    [JsonPropertyName("stopId")]
    public string? StopId { get; set; }

    [JsonPropertyName("stopCode")]
    public string? StopCode { get; set; }
}

public class OtpGeometry
{
    [JsonPropertyName("points")]
    public string Points { get; set; } = string.Empty;
}

public class OtpStep
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("relativeDirection")]
    public string? RelativeDirection { get; set; }

    [JsonPropertyName("streetName")]
    public string? StreetName { get; set; }

    [JsonPropertyName("absoluteDirection")]
    public string? AbsoluteDirection { get; set; }

    [JsonPropertyName("lat")]
    public double Lat { get; set; }

    [JsonPropertyName("lon")]
    public double Lon { get; set; }
}

public class OtpError
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("msg")]
    public string Message { get; set; } = string.Empty;
}
