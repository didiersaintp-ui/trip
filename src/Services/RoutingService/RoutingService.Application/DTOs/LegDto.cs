namespace RoutingService.Application.DTOs;

public record LegDto
{
    public Guid Id { get; init; }
    public int SequenceNumber { get; init; }
    public string Mode { get; init; } = string.Empty;
    public required LocationDto StartLocation { get; init; }
    public required LocationDto EndLocation { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public int DurationSeconds { get; init; }
    public double DistanceMeters { get; init; }
    public List<StepDto> Steps { get; init; } = new();
    public TransitInfoDto? Transit { get; init; }
    public LegMetricsDto Metrics { get; init; } = new();
}

public record StepDto
{
    public Guid Id { get; init; }
    public int SequenceNumber { get; init; }
    public string Instruction { get; init; } = string.Empty;
    public double DistanceMeters { get; init; }
    public int DurationSeconds { get; init; }
    public required LocationDto StartLocation { get; init; }
    public required LocationDto EndLocation { get; init; }
    public string? EncodedPolyline { get; init; }
    public string? ManeuverType { get; init; }
    public string? StreetName { get; init; }
}

public record TransitInfoDto
{
    public string LineName { get; init; } = string.Empty;
    public string? LineShortName { get; init; }
    public string? LineColor { get; init; }
    public string? LineGtfsId { get; init; }
    public string DepartureStop { get; init; } = string.Empty;
    public string ArrivalStop { get; init; } = string.Empty;
    public string? DepartureStopGtfsId { get; init; }
    public string? ArrivalStopGtfsId { get; init; }
    public string? Headsign { get; init; }
    public int NumberOfStops { get; init; }
    public int? RealtimeDelay { get; init; }
    public bool? WheelchairAccessible { get; init; }
    public int? CrowdingLevel { get; init; }
}

public record LegMetricsDto
{
    public decimal Cost { get; init; }
    public double CarbonGrams { get; init; }
    public double CaloriesBurned { get; init; }
    public double ComfortScore { get; init; }
}
