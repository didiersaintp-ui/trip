namespace RoutingService.Application.DTOs;

public record JourneyPreferencesDto
{
    public OptimizationWeightsDto? CustomWeights { get; init; }
    public int? MaxTransfers { get; init; }
    public double? MaxWalkDistance { get; init; }
    public double WalkSpeed { get; init; } = 5.0;
    public double BikeSpeed { get; init; } = 15.0;
    public bool AccessibleOnly { get; init; } = false;
    public bool AvoidStairs { get; init; } = false;
}

public record OptimizationWeightsDto
{
    public double Time { get; init; } = 0.4;
    public double Cost { get; init; } = 0.2;
    public double Carbon { get; init; } = 0.2;
    public double Comfort { get; init; } = 0.15;
    public double Calories { get; init; } = 0.05;
}
