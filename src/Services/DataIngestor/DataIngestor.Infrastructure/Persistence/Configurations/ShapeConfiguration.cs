using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class ShapeConfiguration : IEntityTypeConfiguration<Shape>
{
    public void Configure(EntityTypeBuilder<Shape> builder)
    {
        builder.ToTable("Shapes");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.ShapeId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Latitude)
            .IsRequired()
            .HasPrecision(10, 6);

        builder.Property(s => s.Longitude)
            .IsRequired()
            .HasPrecision(10, 6);

        builder.Property(s => s.Sequence).IsRequired();

        builder.Property(s => s.DistanceTraveled)
            .HasPrecision(10, 2);

        // PostGIS geometry column
        builder.Property(s => s.Geometry)
            .HasColumnType("geometry(Point, 4326)");

        // Indexes
        builder.HasIndex(s => s.ShapeId);
        builder.HasIndex(s => new { s.ShapeId, s.Sequence });
        builder.HasIndex(s => s.NetworkId);

        // Spatial index on geometry
        builder.HasIndex(s => s.Geometry)
            .HasMethod("gist");

        // Audit fields
        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.ModifiedAt);
    }
}
