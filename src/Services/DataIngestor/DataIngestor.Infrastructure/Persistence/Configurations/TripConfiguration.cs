using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for Trip
/// </summary>
public sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable("trips");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.NetworkId)
            .HasColumnName("network_id")
            .IsRequired();

        builder.Property(x => x.RouteId)
            .HasColumnName("route_id")
            .IsRequired();

        builder.Property(x => x.TripId)
            .HasColumnName("trip_id")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.ServiceId)
            .HasColumnName("service_id")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Headsign)
            .HasColumnName("headsign")
            .HasMaxLength(200);

        builder.Property(x => x.ShortName)
            .HasColumnName("short_name")
            .HasMaxLength(50);

        builder.Property(x => x.DirectionId)
            .HasColumnName("direction_id");

        builder.Property(x => x.BlockId)
            .HasColumnName("block_id")
            .HasMaxLength(200);

        builder.Property(x => x.ShapeId)
            .HasColumnName("shape_id")
            .HasMaxLength(200);

        builder.Property(x => x.WheelchairAccessible)
            .HasColumnName("wheelchair_accessible");

        builder.Property(x => x.BikesAllowed)
            .HasColumnName("bikes_allowed");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .HasColumnName("row_version")
            .IsRowVersion();

        // Relationships
        builder.HasMany(x => x.StopTimes)
            .WithOne()
            .HasForeignKey(st => st.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => new { x.NetworkId, x.TripId })
            .IsUnique()
            .HasDatabaseName("ix_trips_network_trip_id");

        builder.HasIndex(x => x.RouteId)
            .HasDatabaseName("ix_trips_route_id");

        builder.HasIndex(x => x.ServiceId)
            .HasDatabaseName("ix_trips_service_id");
    }
}
