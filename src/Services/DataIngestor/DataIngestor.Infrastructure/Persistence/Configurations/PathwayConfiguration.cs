using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class PathwayConfiguration : IEntityTypeConfiguration<Pathway>
{
    public void Configure(EntityTypeBuilder<Pathway> builder)
    {
        builder.ToTable("Pathways");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.PathwayId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.GtfsFromStopId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.GtfsToStopId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.PathwayMode).IsRequired();
        builder.Property(p => p.IsBidirectional).IsRequired();

        builder.Property(p => p.Length).HasPrecision(10, 2);
        builder.Property(p => p.TraversalTime);
        builder.Property(p => p.StairCount);
        builder.Property(p => p.MaxSlope).HasPrecision(5, 2);
        builder.Property(p => p.MinWidth).HasPrecision(5, 2);

        builder.Property(p => p.SignpostedAs).HasMaxLength(500);
        builder.Property(p => p.ReversedSignpostedAs).HasMaxLength(500);

        // Indexes
        builder.HasIndex(p => p.PathwayId);
        builder.HasIndex(p => p.FromStopId);
        builder.HasIndex(p => p.ToStopId);
        builder.HasIndex(p => p.NetworkId);

        // Audit fields
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.ModifiedAt);
    }
}
