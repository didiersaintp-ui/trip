namespace RealtimeService.Application.DTOs;

public class VehiclePositionDto
{
    public string Id { get; set; } = string.Empty;
    public string VehicleId { get; set; } = string.Empty;
    public string? VehicleLabel { get; set; }
    public string? LicensePlate { get; set; }
    public string? TripId { get; set; }
    public string? RouteId { get; set; }
    public int? DirectionId { get; set; }
    public string? StartDate { get; set; }
    public string? StartTime { get; set; }
    public PositionDto Position { get; set; } = new();
    public int? CurrentStopSequence { get; set; }
    public string? CurrentStopId { get; set; }
    public string? CurrentStatus { get; set; }
    public long Timestamp { get; set; }
    public string? CongestionLevel { get; set; }
    public string? OccupancyStatus { get; set; }
    public int? OccupancyPercentage { get; set; }
    public string Source { get; set; } = string.Empty;
}

public class PositionDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public float? Bearing { get; set; }
    public double? Odometer { get; set; }
    public float? Speed { get; set; }
}
