using DataIngestor.Application.DTOs;
using DataIngestor.Application.Queries;
using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Application.Handlers;

/// <summary>
/// Handler for GetNetworksByFeedIdQuery
/// </summary>
public sealed class GetNetworksByFeedIdQueryHandler : IRequestHandler<GetNetworksByFeedIdQuery, IReadOnlyList<NetworkDto>>
{
    private readonly INetworkRepository _repository;
    private readonly ILogger<GetNetworksByFeedIdQueryHandler> _logger;

    public GetNetworksByFeedIdQueryHandler(
        INetworkRepository repository,
        ILogger<GetNetworksByFeedIdQueryHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<NetworkDto>> Handle(GetNetworksByFeedIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving networks for feed: {FeedId}", request.FeedId);

        var networks = await _repository.GetByFeedIdAsync(request.FeedId, cancellationToken);

        return networks.Select(MapToDto).ToList();
    }

    private static NetworkDto MapToDto(Network network)
    {
        return new NetworkDto
        {
            Id = network.Id,
            Name = network.Name,
            Code = network.Code,
            GtfsFeedId = network.GtfsFeedId,
            Timezone = network.Timezone,
            LanguageCode = network.LanguageCode,
            PhoneNumber = network.PhoneNumber,
            WebsiteUrl = network.WebsiteUrl,
            ValidFrom = network.ValidFrom,
            ValidUntil = network.ValidUntil,
            CreatedAt = network.CreatedAt,
            UpdatedAt = network.UpdatedAt
        };
    }
}
