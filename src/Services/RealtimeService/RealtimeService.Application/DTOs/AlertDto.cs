namespace RealtimeService.Application.DTOs;

public class AlertDto
{
    public string Id { get; set; } = string.Empty;
    public string? ExternalId { get; set; }
    public string? Cause { get; set; }
    public string? Effect { get; set; }
    public string Severity { get; set; } = string.Empty;
    public List<TranslatedStringDto> HeaderText { get; set; } = new();
    public List<TranslatedStringDto> DescriptionText { get; set; } = new();
    public List<TranslatedStringDto>? Url { get; set; }
    public List<TimeRangeDto> ActivePeriods { get; set; } = new();
    public List<EntitySelectorDto> InformedEntities { get; set; } = new();
    public long Timestamp { get; set; }
    public string Source { get; set; } = string.Empty;
}

public class TranslatedStringDto
{
    public string Language { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}

public class TimeRangeDto
{
    public long? Start { get; set; }
    public long? End { get; set; }
    public DateTime? StartDateTime { get; set; }
    public DateTime? EndDateTime { get; set; }
}

public class EntitySelectorDto
{
    public string? AgencyId { get; set; }
    public string? RouteId { get; set; }
    public int? RouteType { get; set; }
    public string? TripId { get; set; }
    public string? StopId { get; set; }
    public int? DirectionId { get; set; }
}
