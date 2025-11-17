using DataIngestor.Application.DTOs;
using MediatR;

namespace DataIngestor.Application.Queries;

/// <summary>
/// Query to get networks by GTFS feed ID
/// </summary>
public sealed record GetNetworksByFeedIdQuery : IRequest<IReadOnlyList<NetworkDto>>
{
    public required Guid FeedId { get; init; }
}
