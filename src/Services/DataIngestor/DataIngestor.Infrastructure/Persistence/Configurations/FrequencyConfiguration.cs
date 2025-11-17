using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class FrequencyConfiguration : IEntityTypeConfiguration<Frequency>
{
    public void Configure(EntityTypeBuilder<Frequency> builder)
    {
        builder.ToTable("Frequencies");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.GtfsTripId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.StartTime).IsRequired();
        builder.Property(f => f.EndTime).IsRequired();
        builder.Property(f => f.Headway).IsRequired();
        builder.Property(f => f.ExactTimes);

        // Indexes
        builder.HasIndex(f => f.TripId);
        builder.HasIndex(f => f.GtfsTripId);
        builder.HasIndex(f => f.NetworkId);

        // Audit fields
        builder.Property(f => f.CreatedAt).IsRequired();
        builder.Property(f => f.ModifiedAt);
    }
}
