using MediatR;
using RealtimeService.Application.DTOs;

namespace RealtimeService.Application.Queries;

/// <summary>
/// Query to get service alerts with optional filters
/// </summary>
public record GetAlertsQuery : IRequest<IEnumerable<AlertDto>>
{
    /// <summary>
    /// Filter by specific alert ID
    /// </summary>
    public string? AlertId { get; init; }

    /// <summary>
    /// Filter by route ID
    /// </summary>
    public string? RouteId { get; init; }

    /// <summary>
    /// Filter by stop ID
    /// </summary>
    public string? StopId { get; init; }

    /// <summary>
    /// Filter by trip ID
    /// </summary>
    public string? TripId { get; init; }

    /// <summary>
    /// Only include currently active alerts
    /// </summary>
    public bool OnlyActive { get; init; } = true;

    /// <summary>
    /// Filter by severity level
    /// </summary>
    public string? Severity { get; init; }
}

/// <summary>
/// Query to get a single alert by ID
/// </summary>
public record GetAlertByIdQuery : IRequest<AlertDto?>
{
    public string AlertId { get; init; } = string.Empty;
}
