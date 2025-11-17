using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for StopTime
/// </summary>
public sealed class StopTimeConfiguration : IEntityTypeConfiguration<StopTime>
{
    public void Configure(EntityTypeBuilder<StopTime> builder)
    {
        builder.ToTable("stop_times");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.TripId)
            .HasColumnName("trip_id")
            .IsRequired();

        builder.Property(x => x.StopId)
            .HasColumnName("stop_id")
            .IsRequired();

        builder.Property(x => x.ArrivalTime)
            .HasColumnName("arrival_time")
            .IsRequired();

        builder.Property(x => x.DepartureTime)
            .HasColumnName("departure_time")
            .IsRequired();

        builder.Property(x => x.StopSequence)
            .HasColumnName("stop_sequence")
            .IsRequired();

        builder.Property(x => x.Headsign)
            .HasColumnName("headsign")
            .HasMaxLength(200);

        builder.Property(x => x.PickupType)
            .HasColumnName("pickup_type")
            .IsRequired();

        builder.Property(x => x.DropOffType)
            .HasColumnName("drop_off_type")
            .IsRequired();

        builder.Property(x => x.ContinuousPickup)
            .HasColumnName("continuous_pickup")
            .IsRequired();

        builder.Property(x => x.ContinuousDropOff)
            .HasColumnName("continuous_drop_off")
            .IsRequired();

        builder.Property(x => x.ShapeDistTraveled)
            .HasColumnName("shape_dist_traveled")
            .HasPrecision(10, 2);

        builder.Property(x => x.Timepoint)
            .HasColumnName("timepoint")
            .IsRequired();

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

        // Indexes
        builder.HasIndex(x => x.TripId)
            .HasDatabaseName("ix_stop_times_trip_id");

        builder.HasIndex(x => x.StopId)
            .HasDatabaseName("ix_stop_times_stop_id");

        builder.HasIndex(x => new { x.TripId, x.StopSequence })
            .IsUnique()
            .HasDatabaseName("ix_stop_times_trip_stop_sequence");
    }
}
