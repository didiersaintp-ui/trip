using DataIngestor.Application.Commands;
using DataIngestor.Application.DTOs;
using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for CreateGtfsFeedCommand
/// </summary>
public sealed class CreateGtfsFeedCommandHandler : IRequestHandler<CreateGtfsFeedCommand, GtfsFeedDto>
{
    private readonly IGtfsFeedRepository _repository;
    private readonly ILogger<CreateGtfsFeedCommandHandler> _logger;

    public CreateGtfsFeedCommandHandler(
        IGtfsFeedRepository repository,
        ILogger<CreateGtfsFeedCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<GtfsFeedDto> Handle(CreateGtfsFeedCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating GTFS feed: {Name}", request.Name);

        // Check if feed with same URL already exists
        if (await _repository.ExistsByUrlAsync(request.FeedUrl, cancellationToken))
        {
            throw new InvalidOperationException($"A feed with URL '{request.FeedUrl}' already exists");
        }

        // Create the feed entity
        var feed = GtfsFeed.Create(
            request.Name,
            request.FeedUrl,
            request.Description,
            request.CountryCode,
            request.Region,
            request.ExternalId,
            request.License);

        // Save to repository
        var createdFeed = await _repository.AddAsync(feed, cancellationToken);

        _logger.LogInformation("GTFS feed created successfully with ID: {FeedId}", createdFeed.Id);

        // Map to DTO
        return MapToDto(createdFeed);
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
