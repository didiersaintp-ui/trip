using DataIngestor.Application.DTOs;
using MediatR;

namespace DataIngestor.Application.Queries;

/// <summary>
/// Query to get a GTFS feed by ID
/// </summary>
public sealed record GetGtfsFeedByIdQuery : IRequest<GtfsFeedDto?>
{
    public required Guid Id { get; init; }
}
