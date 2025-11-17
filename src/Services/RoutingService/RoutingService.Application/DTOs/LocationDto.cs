namespace RoutingService.Application.DTOs;

public record LocationDto
{
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public string? Address { get; init; }
    public string? Name { get; init; }
}
