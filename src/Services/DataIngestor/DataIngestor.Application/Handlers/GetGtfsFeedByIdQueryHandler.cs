using DataIngestor.Application.DTOs;
using DataIngestor.Application.Queries;
using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for GetGtfsFeedByIdQuery
/// </summary>
public sealed class GetGtfsFeedByIdQueryHandler : IRequestHandler<GetGtfsFeedByIdQuery, GtfsFeedDto?>
{
    private readonly IGtfsFeedRepository _repository;
    private readonly ILogger<GetGtfsFeedByIdQueryHandler> _logger;

    public GetGtfsFeedByIdQueryHandler(
        IGtfsFeedRepository repository,
        ILogger<GetGtfsFeedByIdQueryHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<GtfsFeedDto?> Handle(GetGtfsFeedByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving GTFS feed: {FeedId}", request.Id);

        var feed = await _repository.GetByIdAsync(request.Id, cancellationToken);

        return feed is null ? null : MapToDto(feed);
    }

    private static GtfsFeedDto MapToDto(GtfsFeed feed)
    {
        return new GtfsFeedDto
        {
            Id = feed.Id,
            Name = feed.Name,
            Description = feed.Description,
            FeedUrl = feed.FeedUrl,
            Status = feed.Status,
            CountryCode = feed.CountryCode,
            Region = feed.Region,
            ExternalId = feed.ExternalId,
            License = feed.License,
            LastImportedAt = feed.LastImportedAt,
            LastImportAttemptAt = feed.LastImportAttemptAt,
            LastImportError = feed.LastImportError,
            FailureCount = feed.FailureCount,
            AutoSyncEnabled = feed.AutoSyncEnabled,
            CreatedAt = feed.CreatedAt,
            UpdatedAt = feed.UpdatedAt
        };
    }
}
