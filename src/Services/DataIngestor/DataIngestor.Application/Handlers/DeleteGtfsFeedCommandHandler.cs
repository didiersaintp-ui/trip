using DataIngestor.Application.Commands;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for DeleteGtfsFeedCommand
/// </summary>
public sealed class DeleteGtfsFeedCommandHandler : IRequestHandler<DeleteGtfsFeedCommand, Unit>
{
    private readonly IGtfsFeedRepository _repository;
    private readonly ILogger<DeleteGtfsFeedCommandHandler> _logger;

    public DeleteGtfsFeedCommandHandler(
        IGtfsFeedRepository repository,
        ILogger<DeleteGtfsFeedCommandHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Unit> Handle(DeleteGtfsFeedCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Deleting GTFS feed: {FeedId}", request.Id);

        // Get the feed
        var feed = await _repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new InvalidOperationException($"GTFS feed with ID '{request.Id}' not found");

        // Delete the feed
        await _repository.DeleteAsync(feed, cancellationToken);

        _logger.LogInformation("GTFS feed deleted successfully: {FeedId}", request.Id);

        return Unit.Value;
    }
}
