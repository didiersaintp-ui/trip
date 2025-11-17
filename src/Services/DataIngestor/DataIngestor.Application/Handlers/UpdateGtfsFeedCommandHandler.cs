using DataIngestor.Application.Commands;
using DataIngestor.Application.DTOs;
using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for UpdateGtfsFeedCommand
/// </summary>
public sealed class UpdateGtfsFeedCommandHandler : IRequestHandler<UpdateGtfsFeedCommand, GtfsFeedDto>
{
    private readonly IGtfsFeedRepository _repository;
    private readonly ILogger<UpdateGtfsFeedCommandHandler> _logger;

    public UpdateGtfsFeedCommandHandler(
        IGtfsFeedRepository repository,
        ILogger<UpdateGtfsFeedCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<GtfsFeedDto> Handle(UpdateGtfsFeedCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Updating GTFS feed: {FeedId}", request.Id);

        // Get the feed
        var feed = await _repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new InvalidOperationException($"GTFS feed with ID '{request.Id}' not found");

        // Update the feed
        feed.Update(
            request.Name,
            request.Description,
            request.FeedUrl,
            request.CountryCode,
            request.Region,
            request.License);

        // Save changes
        await _repository.UpdateAsync(feed, cancellationToken);

        _logger.LogInformation("GTFS feed updated successfully: {FeedId}", feed.Id);

        // Map to DTO
        return MapToDto(feed);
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
