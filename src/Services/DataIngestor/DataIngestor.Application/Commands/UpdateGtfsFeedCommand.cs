using DataIngestor.Application.DTOs;
using MediatR;

namespace DataIngestor.Application.Commands;

/// <summary>
/// Command to update an existing GTFS feed
/// </summary>
public sealed record UpdateGtfsFeedCommand : IRequest<GtfsFeedDto>
{
    public required Guid Id { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? FeedUrl { get; init; }
    public string? CountryCode { get; init; }
    public string? Region { get; init; }
    public string? License { get; init; }
}
