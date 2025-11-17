using DataIngestor.Domain.Entities;
using DataIngestor.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace DataIngestor.Infrastructure.Persistence;

/// <summary>
/// Database context for the DataIngestor service
/// </summary>
public sealed class DataIngestorDbContext : DbContext
{
    public DataIngestorDbContext(DbContextOptions<DataIngestorDbContext> options)
        : base(options)
    {
    }

    public DbSet<GtfsFeed> GtfsFeeds => Set<GtfsFeed>();
    public DbSet<Network> Networks => Set<Network>();
    public DbSet<Agency> Agencies => Set<Agency>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<Stop> Stops => Set<Stop>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<StopTime> StopTimes => Set<StopTime>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations
        modelBuilder.ApplyConfiguration(new GtfsFeedConfiguration());
        modelBuilder.ApplyConfiguration(new NetworkConfiguration());
        modelBuilder.ApplyConfiguration(new AgencyConfiguration());
        modelBuilder.ApplyConfiguration(new RouteConfiguration());
        modelBuilder.ApplyConfiguration(new StopConfiguration());
        modelBuilder.ApplyConfiguration(new TripConfiguration());
        modelBuilder.ApplyConfiguration(new StopTimeConfiguration());

        // Set schema
        modelBuilder.HasDefaultSchema("data_ingestor");
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Update timestamps before saving
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.Entity is BuildingBlocks.Common.Entities.BaseEntity entity)
            {
                if (entry.State == EntityState.Modified)
                {
                    entity.MarkAsModified();
                }
            }
        }
    }
}
