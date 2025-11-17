using MediatR;

namespace DataIngestor.Application.Commands;

/// <summary>
/// Command to import/sync a GTFS feed
/// </summary>
public sealed record ImportGtfsFeedCommand : IRequest<Unit>
{
    public required Guid FeedId { get; init; }
    public bool ForceReimport { get; init; } = false;
}
