using DataIngestor.Application.Commands;
using DataIngestor.Application.DTOs;
using DataIngestor.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestor.API.Controllers;

/// <summary>
/// Controller for managing GTFS feeds
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class GtfsFeedsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<GtfsFeedsController> _logger;

    public GtfsFeedsController(IMediator mediator, ILogger<GtfsFeedsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Gets all GTFS feeds
    /// </summary>
    /// <returns>List of GTFS feeds</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GtfsFeedDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<GtfsFeedDto>>> GetAll(CancellationToken cancellationToken)
    {
        var query = new GetAllGtfsFeedsQuery();
        var feeds = await _mediator.Send(query, cancellationToken);
        return Ok(feeds);
    }

    /// <summary>
    /// Gets a GTFS feed by ID
    /// </summary>
    /// <param name="id">Feed ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>GTFS feed</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(GtfsFeedDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GtfsFeedDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetGtfsFeedByIdQuery { Id = id };
        var feed = await _mediator.Send(query, cancellationToken);

        if (feed is null)
            return NotFound();

        return Ok(feed);
    }

    /// <summary>
    /// Gets networks associated with a GTFS feed
    /// </summary>
    /// <param name="id">Feed ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of networks</returns>
    [HttpGet("{id}/networks")]
    [ProducesResponseType(typeof(IReadOnlyList<NetworkDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NetworkDto>>> GetNetworks(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetNetworksByFeedIdQuery { FeedId = id };
        var networks = await _mediator.Send(query, cancellationToken);
        return Ok(networks);
    }

    /// <summary>
    /// Creates a new GTFS feed
    /// </summary>
    /// <param name="dto">Feed creation data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Created feed</returns>
    [HttpPost]
    [ProducesResponseType(typeof(GtfsFeedDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GtfsFeedDto>> Create(
        [FromBody] CreateGtfsFeedDto dto,
        CancellationToken cancellationToken)
    {
        var command = new CreateGtfsFeedCommand
        {
            Name = dto.Name,
            Description = dto.Description,
            FeedUrl = dto.FeedUrl,
            CountryCode = dto.CountryCode,
            Region = dto.Region,
            ExternalId = dto.ExternalId,
            License = dto.License
        };

        var feed = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = feed.Id }, feed);
    }

    /// <summary>
    /// Updates an existing GTFS feed
    /// </summary>
    /// <param name="id">Feed ID</param>
    /// <param name="dto">Feed update data</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Updated feed</returns>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(GtfsFeedDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GtfsFeedDto>> Update(
        Guid id,
        [FromBody] UpdateGtfsFeedDto dto,
        CancellationToken cancellationToken)
    {
        var command = new UpdateGtfsFeedCommand
        {
            Id = id,
            Name = dto.Name,
            Description = dto.Description,
            FeedUrl = dto.FeedUrl,
            CountryCode = dto.CountryCode,
            Region = dto.Region,
            License = dto.License
        };

        try
        {
            var feed = await _mediator.Send(command, cancellationToken);
            return Ok(feed);
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Deletes a GTFS feed
    /// </summary>
    /// <param name="id">Feed ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>No content</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var command = new DeleteGtfsFeedCommand { Id = id };

        try
        {
            await _mediator.Send(command, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }

    /// <summary>
    /// Imports/synchronizes a GTFS feed
    /// </summary>
    /// <param name="id">Feed ID</param>
    /// <param name="forceReimport">Force re-import even if already imported</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Accepted</returns>
    [HttpPost("{id}/import")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Import(
        Guid id,
        [FromQuery] bool forceReimport = false,
        CancellationToken cancellationToken = default)
    {
        var command = new ImportGtfsFeedCommand
        {
            FeedId = id,
            ForceReimport = forceReimport
        };

        try
        {
            // Start import asynchronously
            _ = Task.Run(async () =>
            {
                try
                {
                    await _mediator.Send(command, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error importing feed {FeedId}", id);
                }
            }, CancellationToken.None);

            return Accepted();
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }
}
