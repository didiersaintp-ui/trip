using MediatR;
using RealtimeService.Application.DTOs;

namespace RealtimeService.Application.Queries;

/// <summary>
/// Query to get trip updates with optional filters
/// </summary>
public record GetTripUpdatesQuery : IRequest<IEnumerable<TripUpdateDto>>
{
    /// <summary>
    /// Filter by specific trip ID
    /// </summary>
    public string? TripId { get; init; }

    /// <summary>
    /// Filter by route ID
    /// </summary>
    public string? RouteId { get; init; }

    /// <summary>
    /// Filter by direction ID
    /// </summary>
    public int? DirectionId { get; init; }

    /// <summary>
    /// Only include active trips (not canceled)
    /// </summary>
    public bool OnlyActive { get; init; } = true;
}

/// <summary>
/// Query to get a single trip update by ID
/// </summary>
public record GetTripUpdateByIdQuery : IRequest<TripUpdateDto?>
{
    public string TripId { get; init; } = string.Empty;
}
