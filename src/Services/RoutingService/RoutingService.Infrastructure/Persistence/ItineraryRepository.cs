using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoutingService.Application.Handlers;
using RoutingService.Domain.Entities;

namespace RoutingService.Infrastructure.Persistence;

public class ItineraryRepository : IItineraryRepository
{
    private readonly RoutingDbContext _context;
    private readonly ILogger<ItineraryRepository> _logger;

    public ItineraryRepository(
        RoutingDbContext context,
        ILogger<ItineraryRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Itinerary?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Itineraries
                .Include(i => i.Legs)
                    .ThenInclude(l => l.Steps)
                .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving itinerary {Id}", id);
            return null;
        }
    }

    public async Task<Guid> SaveAsync(Itinerary itinerary, CancellationToken cancellationToken = default)
    {
        try
        {
            _context.Itineraries.Add(itinerary);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Saved itinerary {Id} to database", itinerary.Id);

            return itinerary.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving itinerary {Id}", itinerary.Id);
            throw;
        }
    }

    public async Task<IEnumerable<Itinerary>> GetUserItinerariesAsync(
        string userId,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Itineraries
                .Where(i => i.UserId == userId)
                .OrderByDescending(i => i.CreatedAt)
                .Take(limit)
                .Include(i => i.Legs)
                    .ThenInclude(l => l.Steps)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving user itineraries for {UserId}", userId);
            return Enumerable.Empty<Itinerary>();
        }
    }
}
