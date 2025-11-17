using MediatR;
using RealtimeService.Application.DTOs;

namespace RealtimeService.Application.Queries;

/// <summary>
/// Query to get vehicle positions with optional filters
/// </summary>
public record GetVehiclePositionsQuery : IRequest<IEnumerable<VehiclePositionDto>>
{
    /// <summary>
    /// Filter by specific vehicle ID
    /// </summary>
    public string? VehicleId { get; init; }

    /// <summary>
    /// Filter by route ID
    /// </summary>
    public string? RouteId { get; init; }

    /// <summary>
    /// Filter by trip ID
    /// </summary>
    public string? TripId { get; init; }

    /// <summary>
    /// Filter by geographic bounds
    /// </summary>
    public GeographicBounds? Bounds { get; init; }
}

/// <summary>
/// Query to get a single vehicle position by ID
/// </summary>
public record GetVehiclePositionByIdQuery : IRequest<VehiclePositionDto?>
{
    public string VehicleId { get; init; } = string.Empty;
}

/// <summary>
/// Geographic bounds for filtering
/// </summary>
public record GeographicBounds
{
    public double MinLatitude { get; init; }
    public double MinLongitude { get; init; }
    public double MaxLatitude { get; init; }
    public double MaxLongitude { get; init; }
}
