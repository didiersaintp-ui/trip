using MediatR;
using RoutingService.Application.DTOs;

namespace RoutingService.Application.Queries;

/// <summary>
/// Query pour récupérer un itinéraire par son ID
/// </summary>
public record GetItineraryQuery : IRequest<ItineraryDto?>
{
    public required Guid ItineraryId { get; init; }
}
