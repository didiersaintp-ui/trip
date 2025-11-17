namespace RoutingService.Application.DTOs;

public record ItineraryDto
{
    public Guid Id { get; init; }
    public required LocationDto Origin { get; init; }
    public required LocationDto Destination { get; init; }
    public DateTime DepartureTime { get; init; }
    public DateTime ArrivalTime { get; init; }
    public int TotalDurationSeconds { get; init; }
    public double TotalDistanceMeters { get; init; }
    public int NumberOfTransfers { get; init; }
    public required List<LegDto> Legs { get; init; }
    public string Profile { get; init; } = "Fastest";
    public ItineraryMetricsDto Metrics { get; init; } = new();
    public double OverallScore { get; init; }
}

public record ItineraryMetricsDto
{
    public decimal TotalCost { get; init; }
    public double TotalCarbonGrams { get; init; }
    public double TotalCaloriesBurned { get; init; }
    public double ComfortScore { get; init; }
    public double TotalWalkDistanceMeters { get; init; }
    public int TotalWalkDurationSeconds { get; init; }
    public int TotalWaitingTimeSeconds { get; init; }
    public CriteriaScoresDto DetailedScores { get; init; } = new();
}

public record CriteriaScoresDto
{
    public double TimeScore { get; init; }
    public double CostScore { get; init; }
    public double CarbonScore { get; init; }
    public double ComfortScore { get; init; }
    public double CaloriesScore { get; init; }
}
