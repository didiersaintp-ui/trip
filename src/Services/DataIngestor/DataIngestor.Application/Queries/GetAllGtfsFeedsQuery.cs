using DataIngestor.Application.DTOs;
using MediatR;

namespace DataIngestor.Application.Queries;

/// <summary>
/// Query to get all GTFS feeds
/// </summary>
public sealed record GetAllGtfsFeedsQuery : IRequest<IReadOnlyList<GtfsFeedDto>>
{
}
