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
    public DbSet<Calendar> Calendars => Set<Calendar>();
    public DbSet<CalendarDate> CalendarDates => Set<CalendarDate>();
    public DbSet<Shape> Shapes => Set<Shape>();
    public DbSet<Frequency> Frequencies => Set<Frequency>();
    public DbSet<Transfer> Transfers => Set<Transfer>();
    public DbSet<Pathway> Pathways => Set<Pathway>();
    public DbSet<Level> Levels => Set<Level>();
    public DbSet<FeedInfo> FeedInfos => Set<FeedInfo>();
    public DbSet<FareAttribute> FareAttributes => Set<FareAttribute>();
    public DbSet<FareRule> FareRules => Set<FareRule>();
    public DbSet<Attribution> Attributions => Set<Attribution>();
    public DbSet<Translation> Translations => Set<Translation>();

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
        modelBuilder.ApplyConfiguration(new CalendarConfiguration());
        modelBuilder.ApplyConfiguration(new CalendarDateConfiguration());
        modelBuilder.ApplyConfiguration(new ShapeConfiguration());
        modelBuilder.ApplyConfiguration(new FrequencyConfiguration());
        modelBuilder.ApplyConfiguration(new TransferConfiguration());
        modelBuilder.ApplyConfiguration(new PathwayConfiguration());
        modelBuilder.ApplyConfiguration(new LevelConfiguration());
        modelBuilder.ApplyConfiguration(new FeedInfoConfiguration());
        modelBuilder.ApplyConfiguration(new FareAttributeConfiguration());
        modelBuilder.ApplyConfiguration(new FareRuleConfiguration());
        modelBuilder.ApplyConfiguration(new AttributionConfiguration());
        modelBuilder.ApplyConfiguration(new TranslationConfiguration());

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
