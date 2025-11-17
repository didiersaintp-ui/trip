using DataIngestor.Application.DTOs;
using DataIngestor.Application.Queries;
using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for GetAllGtfsFeedsQuery
/// </summary>
public sealed class GetAllGtfsFeedsQueryHandler : IRequestHandler<GetAllGtfsFeedsQuery, IReadOnlyList<GtfsFeedDto>>
{
    private readonly IGtfsFeedRepository _repository;
    private readonly ILogger<GetAllGtfsFeedsQueryHandler> _logger;

    public GetAllGtfsFeedsQueryHandler(
        IGtfsFeedRepository repository,
        ILogger<GetAllGtfsFeedsQueryHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<GtfsFeedDto>> Handle(GetAllGtfsFeedsQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving all GTFS feeds");

        var feeds = await _repository.GetAllAsync(cancellationToken);

        return feeds.Select(MapToDto).ToList();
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
