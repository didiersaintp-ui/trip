using DataIngestor.Application.Commands;
using DataIngestor.Domain.Enums;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;
using Quartz;

namespace DataIngestor.Infrastructure.BackgroundJobs;

/// <summary>
/// Background job for automatic GTFS feed synchronization
/// Runs daily to import/update feeds with auto-sync enabled
/// </summary>
[DisallowConcurrentExecution]
public sealed class GtfsSyncJob : IJob
{
    private readonly IGtfsFeedRepository _feedRepository;
    private readonly IMediator _mediator;
    private readonly ILogger<GtfsSyncJob> _logger;

    public GtfsSyncJob(
        IGtfsFeedRepository feedRepository,
        IMediator mediator,
        ILogger<GtfsSyncJob> logger)
    {
        _feedRepository = feedRepository;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Starting GTFS synchronization job");

        try
        {
            // Get all feeds with auto-sync enabled
            var feeds = await _feedRepository.GetAutoSyncEnabledAsync(context.CancellationToken);

            _logger.LogInformation("Found {Count} feeds to synchronize", feeds.Count);

            var successCount = 0;
            var failureCount = 0;

            foreach (var feed in feeds)
            {
                try
                {
                    // Skip if already importing
                    if (feed.Status == FeedStatus.Downloading || feed.Status == FeedStatus.Importing)
                    {
                        _logger.LogInformation(
                            "Skipping feed {FeedId} ({Name}) - already in progress",
                            feed.Id,
                            feed.Name);
                        continue;
                    }

                    // Skip if too many consecutive failures
                    if (feed.FailureCount >= 5)
                    {
                        _logger.LogWarning(
                            "Skipping feed {FeedId} ({Name}) - too many consecutive failures ({Count})",
                            feed.Id,
                            feed.Name,
                            feed.FailureCount);
                        continue;
                    }

                    _logger.LogInformation(
                        "Synchronizing feed {FeedId} ({Name})",
                        feed.Id,
                        feed.Name);

                    // Import the feed
                    var command = new ImportGtfsFeedCommand
                    {
                        FeedId = feed.Id,
                        ForceReimport = false
                    };

                    await _mediator.Send(command, context.CancellationToken);

                    successCount++;

                    _logger.LogInformation(
                        "Successfully synchronized feed {FeedId} ({Name})",
                        feed.Id,
                        feed.Name);
                }
                catch (Exception ex)
                {
                    failureCount++;
                    _logger.LogError(
                        ex,
                        "Error synchronizing feed {FeedId} ({Name})",
                        feed.Id,
                        feed.Name);
                }

                // Add delay between feeds to avoid overwhelming the system
                await Task.Delay(TimeSpan.FromSeconds(5), context.CancellationToken);
            }

            _logger.LogInformation(
                "GTFS synchronization job completed. Success: {SuccessCount}, Failures: {FailureCount}",
                successCount,
                failureCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing GTFS synchronization job");
            throw;
        }
    }
}
