using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class TransferConfiguration : IEntityTypeConfiguration<Transfer>
{
    public void Configure(EntityTypeBuilder<Transfer> builder)
    {
        builder.ToTable("Transfers");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.GtfsFromStopId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.GtfsToStopId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.TransferType).IsRequired();
        builder.Property(t => t.MinTransferTime);

        // Indexes
        builder.HasIndex(t => t.FromStopId);
        builder.HasIndex(t => t.ToStopId);
        builder.HasIndex(t => new { t.FromStopId, t.ToStopId });
        builder.HasIndex(t => t.NetworkId);

        // Audit fields
        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.ModifiedAt);
    }
}
