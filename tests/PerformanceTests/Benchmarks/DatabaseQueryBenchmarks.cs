using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Microsoft.EntityFrameworkCore;
using BookingService.Infrastructure.Persistence;
using RoutingService.Infrastructure.Persistence;

namespace PerformanceTests.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RunStrategy.Throughput, warmupCount: 3, iterationCount: 10)]
public class DatabaseQueryBenchmarks
{
    private BookingDbContext _bookingContext = null!;
    private RoutingDbContext _routingContext = null!;

    [GlobalSetup]
    public void Setup()
    {
        var bookingOptions = new DbContextOptionsBuilder<BookingDbContext>()
            .UseNpgsql("Host=localhost;Database=bookingdb_bench;Username=postgres;Password=postgres")
            .Options;
        _bookingContext = new BookingDbContext(bookingOptions);

        var routingOptions = new DbContextOptionsBuilder<RoutingDbContext>()
            .UseNpgsql("Host=localhost;Database=routingdb_bench;Username=postgres;Password=postgres")
            .Options;
        _routingContext = new RoutingDbContext(routingOptions);

        // Seed data
        SeedTestData().Wait();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _bookingContext.Dispose();
        _routingContext.Dispose();
    }

    [Benchmark(Description = "Simple query - Get booking by ID")]
    public async Task QueryBookingById()
    {
        var bookingId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var booking = await _bookingContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId);
    }

    [Benchmark(Description = "Complex query - Get bookings with passengers")]
    public async Task QueryBookingsWithPassengers()
    {
        var userId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var bookings = await _bookingContext.Bookings
            .Include(b => b.Passengers)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Take(10)
            .ToListAsync();
    }

    [Benchmark(Description = "Spatial query - Find stops within radius")]
    public async Task SpatialQueryStopsWithinRadius()
    {
        // PostGIS query: Find all stops within 1km of a point
        var latitude = 48.8566;
        var longitude = 2.3522;
        var radiusMeters = 1000;

        var stops = await _routingContext.Stops
            .Where(s => s.Location.Distance(new NetTopologySuite.Geometries.Point(longitude, latitude)) <= radiusMeters)
            .ToListAsync();
    }

    [Benchmark(Description = "Spatial query - Find nearest stops")]
    public async Task SpatialQueryNearestStops()
    {
        var latitude = 48.8566;
        var longitude = 2.3522;
        var point = new NetTopologySuite.Geometries.Point(longitude, latitude) { SRID = 4326 };

        var nearestStops = await _routingContext.Stops
            .OrderBy(s => s.Location.Distance(point))
            .Take(10)
            .ToListAsync();
    }

    [Benchmark(Description = "Aggregation query - Count bookings by status")]
    public async Task AggregationQueryBookingsByStatus()
    {
        var stats = await _bookingContext.Bookings
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
    }

    [Benchmark(Description = "Complex join - Bookings with itinerary details")]
    public async Task ComplexJoinBookingsWithItineraries()
    {
        var bookings = await _bookingContext.Bookings
            .Include(b => b.Passengers)
            .Join(
                _routingContext.Itineraries,
                b => b.ItineraryId,
                i => i.Id,
                (b, i) => new { Booking = b, Itinerary = i }
            )
            .Take(100)
            .ToListAsync();
    }

    [Benchmark(Description = "Bulk insert - 1,000 bookings")]
    public async Task BulkInsertBookings()
    {
        var bookings = GenerateBookings(1000);
        await _bookingContext.Bookings.AddRangeAsync(bookings);
        await _bookingContext.SaveChangesAsync();

        // Cleanup
        _bookingContext.Bookings.RemoveRange(bookings);
        await _bookingContext.SaveChangesAsync();
    }

    [Benchmark(Description = "Pagination - Page 10 of bookings")]
    public async Task PaginationQueryPage10()
    {
        var pageNumber = 10;
        var pageSize = 20;

        var bookings = await _bookingContext.Bookings
            .OrderByDescending(b => b.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    [Benchmark(Description = "Full-text search - Search stops by name")]
    public async Task FullTextSearchStops()
    {
        var searchTerm = "Gare";
        var stops = await _routingContext.Stops
            .Where(s => EF.Functions.ILike(s.Name, $"%{searchTerm}%"))
            .Take(20)
            .ToListAsync();
    }

    private async Task SeedTestData()
    {
        if (!await _bookingContext.Bookings.AnyAsync())
        {
            var bookings = GenerateBookings(10000);
            await _bookingContext.Bookings.AddRangeAsync(bookings);
            await _bookingContext.SaveChangesAsync();
        }

        if (!await _routingContext.Stops.AnyAsync())
        {
            var stops = GenerateStops(5000);
            await _routingContext.Stops.AddRangeAsync(stops);
            await _routingContext.SaveChangesAsync();
        }
    }

    private List<Booking> GenerateBookings(int count)
    {
        var bookings = new List<Booking>();
        var random = new Random(42);

        for (int i = 0; i < count; i++)
        {
            bookings.Add(new Booking
            {
                Id = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                ItineraryId = Guid.NewGuid(),
                Status = (BookingStatus)random.Next(0, 4),
                TotalPrice = (decimal)(random.NextDouble() * 100),
                CreatedAt = DateTime.UtcNow.AddDays(-random.Next(0, 365))
            });
        }

        return bookings;
    }

    private List<Stop> GenerateStops(int count)
    {
        var stops = new List<Stop>();
        var random = new Random(42);

        for (int i = 0; i < count; i++)
        {
            stops.Add(new Stop
            {
                Id = Guid.NewGuid(),
                StopId = $"STOP_{i}",
                Name = $"Stop {i}",
                Location = new NetTopologySuite.Geometries.Point(
                    2.3522 + (random.NextDouble() - 0.5) * 0.2,
                    48.8566 + (random.NextDouble() - 0.5) * 0.2
                ) { SRID = 4326 }
            });
        }

        return stops;
    }
}
