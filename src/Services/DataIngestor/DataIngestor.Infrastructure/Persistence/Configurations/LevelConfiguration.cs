using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class LevelConfiguration : IEntityTypeConfiguration<Level>
{
    public void Configure(EntityTypeBuilder<Level> builder)
    {
        builder.ToTable("Levels");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.LevelId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(l => l.LevelIndex)
            .IsRequired()
            .HasPrecision(5, 2);

        builder.Property(l => l.LevelName).HasMaxLength(200);

        // Indexes
        builder.HasIndex(l => l.LevelId);
        builder.HasIndex(l => l.NetworkId);

        // Audit fields
        builder.Property(l => l.CreatedAt).IsRequired();
        builder.Property(l => l.ModifiedAt);
    }
}
