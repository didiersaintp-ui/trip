using DataIngestor.Application.Commands;
using DataIngestor.Domain.Repositories;
using DataIngestor.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for ImportGtfsFeedCommand
/// </summary>
public sealed class ImportGtfsFeedCommandHandler : IRequestHandler<ImportGtfsFeedCommand, Unit>
{
    private readonly IGtfsFeedRepository _feedRepository;
    private readonly INetworkRepository _networkRepository;
    private readonly IGtfsDownloaderService _downloaderService;
    private readonly IGtfsParserService _parserService;
    private readonly ILogger<ImportGtfsFeedCommandHandler> _logger;

    public ImportGtfsFeedCommandHandler(
        IGtfsFeedRepository feedRepository,
        INetworkRepository networkRepository,
        IGtfsDownloaderService downloaderService,
        IGtfsParserService parserService,
        ILogger<ImportGtfsFeedCommandHandler> logger)
    {
        _feedRepository = feedRepository;
        _networkRepository = networkRepository;
        _downloaderService = downloaderService;
        _parserService = parserService;
        _logger = logger;
    }

    public async Task<Unit> Handle(ImportGtfsFeedCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting import for GTFS feed: {FeedId}", request.FeedId);

        // Get the feed
        var feed = await _feedRepository.GetByIdAsync(request.FeedId, cancellationToken)
            ?? throw new InvalidOperationException($"GTFS feed with ID '{request.FeedId}' not found");

        try
        {
            // Mark as downloading
            feed.MarkAsDownloading();
            await _feedRepository.UpdateAsync(feed, cancellationToken);

            // Download the feed
            var tempPath = Path.Combine(Path.GetTempPath(), $"gtfs_{feed.Id}.zip");
            _logger.LogInformation("Downloading GTFS feed from: {Url}", feed.FeedUrl);

            var filePath = await _downloaderService.DownloadAsync(feed.FeedUrl, tempPath, cancellationToken);

            // Validate the feed
            _logger.LogInformation("Validating GTFS feed: {FeedId}", feed.Id);
            var isValid = await _parserService.ValidateAsync(filePath, cancellationToken);

            if (!isValid)
            {
                var errors = await _parserService.GetValidationErrorsAsync(filePath, cancellationToken);
                var errorMessage = $"GTFS feed validation failed: {string.Join(", ", errors)}";
                _logger.LogError(errorMessage);
                feed.MarkImportFailed(errorMessage);
                await _feedRepository.UpdateAsync(feed, cancellationToken);
                return Unit.Value;
            }

            // Mark as importing
            feed.MarkAsImporting();
            await _feedRepository.UpdateAsync(feed, cancellationToken);

            // Parse the feed
            _logger.LogInformation("Parsing GTFS feed: {FeedId}", feed.Id);
            var network = await _parserService.ParseAsync(feed.Id, filePath, cancellationToken);

            // Save the network
            _logger.LogInformation("Saving network data for feed: {FeedId}", feed.Id);
            await _networkRepository.AddAsync(network, cancellationToken);

            // Mark as success
            feed.MarkImportSuccess();
            await _feedRepository.UpdateAsync(feed, cancellationToken);

            _logger.LogInformation("GTFS feed import completed successfully: {FeedId}", feed.Id);

            // Clean up temp file
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error importing GTFS feed: {FeedId}", feed.Id);
            feed.MarkImportFailed(ex.Message);
            await _feedRepository.UpdateAsync(feed, cancellationToken);
            throw;
        }

        return Unit.Value;
    }
}
