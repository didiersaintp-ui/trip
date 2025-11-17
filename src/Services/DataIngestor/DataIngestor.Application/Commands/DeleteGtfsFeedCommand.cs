using MediatR;

namespace DataIngestor.Application.Commands;

/// <summary>
/// Command to delete a GTFS feed
/// </summary>
public sealed record DeleteGtfsFeedCommand : IRequest<Unit>
{
    public required Guid Id { get; init; }
}
