using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetTopologySuite.Geometries;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for Stop
/// </summary>
public sealed class StopConfiguration : IEntityTypeConfiguration<Stop>
{
    public void Configure(EntityTypeBuilder<Stop> builder)
    {
        builder.ToTable("stops");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.NetworkId)
            .HasColumnName("network_id")
            .IsRequired();

        builder.Property(x => x.StopId)
            .HasColumnName("stop_id")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.StopCode)
            .HasColumnName("stop_code")
            .HasMaxLength(50);

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        builder.Property(x => x.Url)
            .HasColumnName("url")
            .HasMaxLength(500);

        builder.Property(x => x.LocationType)
            .HasColumnName("location_type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ParentStationId)
            .HasColumnName("parent_station_id");

        builder.Property(x => x.Timezone)
            .HasColumnName("timezone")
            .HasMaxLength(100);

        builder.Property(x => x.WheelchairBoarding)
            .HasColumnName("wheelchair_boarding");

        builder.Property(x => x.PlatformCode)
            .HasColumnName("platform_code")
            .HasMaxLength(50);

        builder.Property(x => x.ZoneId)
            .HasColumnName("zone_id")
            .HasMaxLength(50);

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

        // Complex type for Location (GeoLocation value object)
        builder.OwnsOne(x => x.Location, location =>
        {
            location.Property(l => l.Latitude)
                .HasColumnName("latitude")
                .HasPrecision(10, 8);

            location.Property(l => l.Longitude)
                .HasColumnName("longitude")
                .HasPrecision(11, 8);

            location.Property(l => l.Point)
                .HasColumnName("location")
                .HasColumnType("geography (point, 4326)");
        });

        // Indexes
        builder.HasIndex(x => new { x.NetworkId, x.StopId })
            .IsUnique()
            .HasDatabaseName("ix_stops_network_stop_id");

        builder.HasIndex(x => x.LocationType)
            .HasDatabaseName("ix_stops_location_type");

        // Spatial index for location
        builder.HasIndex("Location_Point")
            .HasMethod("GIST")
            .HasDatabaseName("ix_stops_location");
    }
}
