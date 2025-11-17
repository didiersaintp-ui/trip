using Microsoft.EntityFrameworkCore;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Persistence;

/// <summary>
/// DbContext pour stocker l'historique des recherches d'itinéraires
/// Utilisé pour analytics et recommandations
/// </summary>
public class RoutingDbContext : DbContext
{
    public RoutingDbContext(DbContextOptions<RoutingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Itinerary> Itineraries { get; set; } = null!;
    public DbSet<Leg> Legs { get; set; } = null!;
    public DbSet<Step> Steps { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Itinerary configuration
        modelBuilder.Entity<Itinerary>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.OwnsOne(e => e.Origin, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("OriginLatitude");
                location.Property(l => l.Longitude).HasColumnName("OriginLongitude");
                location.Property(l => l.Address).HasColumnName("OriginAddress");
                location.Property(l => l.Name).HasColumnName("OriginName");
            });

            entity.OwnsOne(e => e.Destination, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("DestinationLatitude");
                location.Property(l => l.Longitude).HasColumnName("DestinationLongitude");
                location.Property(l => l.Address).HasColumnName("DestinationAddress");
                location.Property(l => l.Name).HasColumnName("DestinationName");
            });

            entity.OwnsOne(e => e.Metrics, metrics =>
            {
                metrics.Property(m => m.TotalCost).HasColumnName("TotalCost");
                metrics.Property(m => m.TotalCarbonGrams).HasColumnName("TotalCarbonGrams");
                metrics.Property(m => m.TotalCaloriesBurned).HasColumnName("TotalCaloriesBurned");
                metrics.Property(m => m.ComfortScore).HasColumnName("ComfortScore");
                metrics.Property(m => m.TotalWalkDistanceMeters).HasColumnName("TotalWalkDistanceMeters");
                metrics.Property(m => m.TotalWalkDurationSeconds).HasColumnName("TotalWalkDurationSeconds");
                metrics.Property(m => m.TotalWaitingTimeSeconds).HasColumnName("TotalWaitingTimeSeconds");

                metrics.OwnsOne(m => m.DetailedScores, scores =>
                {
                    scores.Property(s => s.TimeScore).HasColumnName("TimeScore");
                    scores.Property(s => s.CostScore).HasColumnName("CostScore");
                    scores.Property(s => s.CarbonScore).HasColumnName("CarbonScore");
                    scores.Property(s => s.ComfortScore).HasColumnName("DetailedComfortScore");
                    scores.Property(s => s.CaloriesScore).HasColumnName("CaloriesScore");
                });
            });

            entity.HasMany(e => e.Legs)
                .WithOne()
                .HasForeignKey(l => l.ItineraryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Profile);
        });

        // Leg configuration
        modelBuilder.Entity<Leg>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.OwnsOne(e => e.StartLocation, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("StartLatitude");
                location.Property(l => l.Longitude).HasColumnName("StartLongitude");
                location.Property(l => l.Address).HasColumnName("StartAddress");
                location.Property(l => l.Name).HasColumnName("StartName");
            });

            entity.OwnsOne(e => e.EndLocation, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("EndLatitude");
                location.Property(l => l.Longitude).HasColumnName("EndLongitude");
                location.Property(l => l.Address).HasColumnName("EndAddress");
                location.Property(l => l.Name).HasColumnName("EndName");
            });

            entity.OwnsOne(e => e.Transit, transit =>
            {
                transit.Property(t => t.LineName).HasColumnName("LineName");
                transit.Property(t => t.LineShortName).HasColumnName("LineShortName");
                transit.Property(t => t.LineColor).HasColumnName("LineColor");
                transit.Property(t => t.LineGtfsId).HasColumnName("LineGtfsId");
                transit.Property(t => t.DepartureStop).HasColumnName("DepartureStop");
                transit.Property(t => t.ArrivalStop).HasColumnName("ArrivalStop");
                transit.Property(t => t.DepartureStopGtfsId).HasColumnName("DepartureStopGtfsId");
                transit.Property(t => t.ArrivalStopGtfsId).HasColumnName("ArrivalStopGtfsId");
                transit.Property(t => t.Headsign).HasColumnName("Headsign");
                transit.Property(t => t.NumberOfStops).HasColumnName("NumberOfStops");
                transit.Property(t => t.RealtimeDelay).HasColumnName("RealtimeDelay");
                transit.Property(t => t.WheelchairAccessible).HasColumnName("WheelchairAccessible");
                transit.Property(t => t.CrowdingLevel).HasColumnName("CrowdingLevel");
            });

            entity.OwnsOne(e => e.Metrics, metrics =>
            {
                metrics.Property(m => m.Cost).HasColumnName("LegCost");
                metrics.Property(m => m.CarbonGrams).HasColumnName("LegCarbonGrams");
                metrics.Property(m => m.CaloriesBurned).HasColumnName("LegCaloriesBurned");
                metrics.Property(m => m.ComfortScore).HasColumnName("LegComfortScore");
            });

            entity.HasMany(e => e.Steps)
                .WithOne()
                .HasForeignKey(s => s.LegId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.ItineraryId);
        });

        // Step configuration
        modelBuilder.Entity<Step>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.OwnsOne(e => e.StartLocation, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("StepStartLatitude");
                location.Property(l => l.Longitude).HasColumnName("StepStartLongitude");
                location.Property(l => l.Address).HasColumnName("StepStartAddress");
                location.Property(l => l.Name).HasColumnName("StepStartName");
            });

            entity.OwnsOne(e => e.EndLocation, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("StepEndLatitude");
                location.Property(l => l.Longitude).HasColumnName("StepEndLongitude");
                location.Property(l => l.Address).HasColumnName("StepEndAddress");
                location.Property(l => l.Name).HasColumnName("StepEndName");
            });

            entity.HasIndex(e => e.LegId);
        });
    }
}
