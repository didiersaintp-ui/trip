using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class FareRuleConfiguration : IEntityTypeConfiguration<FareRule>
{
    public void Configure(EntityTypeBuilder<FareRule> builder)
    {
        builder.ToTable("FareRules");

        builder.HasKey(fr => fr.Id);

        builder.Property(fr => fr.GtfsFareId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(fr => fr.GtfsRouteId).HasMaxLength(100);
        builder.Property(fr => fr.OriginId).HasMaxLength(100);
        builder.Property(fr => fr.DestinationId).HasMaxLength(100);
        builder.Property(fr => fr.ContainsId).HasMaxLength(100);

        // Indexes
        builder.HasIndex(fr => fr.FareAttributeId);
        builder.HasIndex(fr => fr.RouteId);
        builder.HasIndex(fr => fr.NetworkId);

        // Audit fields
        builder.Property(fr => fr.CreatedAt).IsRequired();
        builder.Property(fr => fr.ModifiedAt);
    }
}
