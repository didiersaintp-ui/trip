namespace RealtimeService.Application.DTOs;

public class TripUpdateDto
{
    public string Id { get; set; } = string.Empty;
    public string TripId { get; set; } = string.Empty;
    public string RouteId { get; set; } = string.Empty;
    public int? DirectionId { get; set; }
    public string StartDate { get; set; } = string.Empty;
    public string? StartTime { get; set; }
    public string ScheduleRelationship { get; set; } = string.Empty;
    public string? VehicleId { get; set; }
    public List<StopTimeUpdateDto> StopTimeUpdates { get; set; } = new();
    public long Timestamp { get; set; }
    public string Source { get; set; } = string.Empty;
}

public class StopTimeUpdateDto
{
    public string Id { get; set; } = string.Empty;
    public int StopSequence { get; set; }
    public string StopId { get; set; } = string.Empty;
    public StopTimeEventDto? Arrival { get; set; }
    public StopTimeEventDto? Departure { get; set; }
    public string ScheduleRelationship { get; set; } = string.Empty;
}

public class StopTimeEventDto
{
    public int? Delay { get; set; }
    public long? Time { get; set; }
    public int? Uncertainty { get; set; }
    public string? DelayDescription { get; set; }
}
