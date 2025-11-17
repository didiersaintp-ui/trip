using System.Text.Json.Serialization;

namespace RoutingService.Infrastructure.Engines.Models;

public class OsrmRouteResponse
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("routes")]
    public List<OsrmRoute> Routes { get; set; } = new();

    [JsonPropertyName("waypoints")]
    public List<OsrmWaypoint> Waypoints { get; set; } = new();
}

public class OsrmRoute
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("duration")]
    public double Duration { get; set; }

    [JsonPropertyName("geometry")]
    public string? Geometry { get; set; }

    [JsonPropertyName("legs")]
    public List<OsrmLeg> Legs { get; set; } = new();
}

public class OsrmLeg
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("duration")]
    public double Duration { get; set; }

    [JsonPropertyName("steps")]
    public List<OsrmStep> Steps { get; set; } = new();
}

public class OsrmStep
{
    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("duration")]
    public double Duration { get; set; }

    [JsonPropertyName("geometry")]
    public string? Geometry { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = string.Empty;

    [JsonPropertyName("maneuver")]
    public OsrmManeuver? Maneuver { get; set; }

    [JsonPropertyName("intersections")]
    public List<OsrmIntersection>? Intersections { get; set; }
}

public class OsrmManeuver
{
    [JsonPropertyName("location")]
    public List<double> Location { get; set; } = new();

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("modifier")]
    public string? Modifier { get; set; }

    [JsonPropertyName("bearing_before")]
    public int BearingBefore { get; set; }

    [JsonPropertyName("bearing_after")]
    public int BearingAfter { get; set; }
}

public class OsrmIntersection
{
    [JsonPropertyName("location")]
    public List<double> Location { get; set; } = new();

    [JsonPropertyName("bearings")]
    public List<int> Bearings { get; set; } = new();

    [JsonPropertyName("entry")]
    public List<bool> Entry { get; set; } = new();

    [JsonPropertyName("in")]
    public int? In { get; set; }

    [JsonPropertyName("out")]
    public int? Out { get; set; }
}

public class OsrmWaypoint
{
    [JsonPropertyName("location")]
    public List<double> Location { get; set; } = new();

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("hint")]
    public string? Hint { get; set; }
}
