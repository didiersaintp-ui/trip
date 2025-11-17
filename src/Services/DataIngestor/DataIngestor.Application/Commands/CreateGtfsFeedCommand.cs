using DataIngestor.Application.DTOs;
using MediatR;

namespace DataIngestor.Application.Commands;

/// <summary>
/// Command to create a new GTFS feed
/// </summary>
public sealed record CreateGtfsFeedCommand : IRequest<GtfsFeedDto>
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required string FeedUrl { get; init; }
    public string? CountryCode { get; init; }
    public string? Region { get; init; }
    public string? ExternalId { get; init; }
    public string? License { get; init; }
}
