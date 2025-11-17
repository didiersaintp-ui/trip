using Microsoft.EntityFrameworkCore;
using RealtimeService.Domain.Entities;

namespace RealtimeService.Infrastructure.Persistence;

/// <summary>
/// Database context for real-time data (used for persistence/archiving, not primary storage)
/// Primary storage is Redis for performance
/// </summary>
public class RealtimeDbContext : DbContext
{
    public RealtimeDbContext(DbContextOptions<RealtimeDbContext> options) : base(options)
    {
    }

    public DbSet<TripUpdate> TripUpdates { get; set; }
    public DbSet<VehiclePosition> VehiclePositions { get; set; }
    public DbSet<Alert> Alerts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // TripUpdate configuration
        modelBuilder.Entity<TripUpdate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TripId);
            entity.HasIndex(e => e.RouteId);
            entity.HasIndex(e => new { e.TripId, e.StartDate });
            entity.HasIndex(e => e.Timestamp);
            entity.Property(e => e.TripId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.RouteId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.StartDate).IsRequired().HasMaxLength(8);
            entity.Property(e => e.ScheduleRelationship).HasMaxLength(50);
            entity.Property(e => e.Source).HasMaxLength(50);

            // Owned types for nested objects
            entity.OwnsMany(e => e.StopTimeUpdates, stu =>
            {
                stu.WithOwner().HasForeignKey("TripUpdateId");
                stu.HasKey("Id");
                stu.Property(s => s.StopId).IsRequired().HasMaxLength(100);
                stu.Property(s => s.ScheduleRelationship).HasMaxLength(50);
                stu.OwnsOne(s => s.Arrival);
                stu.OwnsOne(s => s.Departure);
            });
        });

        // VehiclePosition configuration
        modelBuilder.Entity<VehiclePosition>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.VehicleId).IsUnique();
            entity.HasIndex(e => e.RouteId);
            entity.HasIndex(e => e.TripId);
            entity.HasIndex(e => e.Timestamp);
            entity.Property(e => e.VehicleId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Source).HasMaxLength(50);

            // Owned type for Position
            entity.OwnsOne(e => e.Position, p =>
            {
                p.Property(pos => pos.Latitude).IsRequired();
                p.Property(pos => pos.Longitude).IsRequired();
            });
        });

        // Alert configuration
        modelBuilder.Entity<Alert>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.ExternalId);
            entity.HasIndex(e => e.Timestamp);
            entity.Property(e => e.Severity).HasMaxLength(50);
            entity.Property(e => e.Source).HasMaxLength(50);

            // Owned types for nested objects
            entity.OwnsMany(e => e.HeaderText, ht =>
            {
                ht.WithOwner().HasForeignKey("AlertId");
                ht.Property(t => t.Language).HasMaxLength(10);
                ht.Property(t => t.Text).HasMaxLength(500);
            });

            entity.OwnsMany(e => e.DescriptionText, dt =>
            {
                dt.WithOwner().HasForeignKey("AlertId");
                dt.Property(t => t.Language).HasMaxLength(10);
                dt.Property(t => t.Text).HasMaxLength(2000);
            });

            entity.OwnsMany(e => e.Url, url =>
            {
                url.WithOwner().HasForeignKey("AlertId");
                url.Property(t => t.Language).HasMaxLength(10);
                url.Property(t => t.Text).HasMaxLength(500);
            });

            entity.OwnsMany(e => e.ActivePeriods, ap =>
            {
                ap.WithOwner().HasForeignKey("AlertId");
            });

            entity.OwnsMany(e => e.InformedEntities, ie =>
            {
                ie.WithOwner().HasForeignKey("AlertId");
                ie.Property(i => i.RouteId).HasMaxLength(100);
                ie.Property(i => i.TripId).HasMaxLength(100);
                ie.Property(i => i.StopId).HasMaxLength(100);
            });
        });
    }
}
