using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class TranslationConfiguration : IEntityTypeConfiguration<Translation>
{
    public void Configure(EntityTypeBuilder<Translation> builder)
    {
        builder.ToTable("Translations");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.TableName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.FieldName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Language)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(t => t.Translation)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(t => t.RecordId).HasMaxLength(100);
        builder.Property(t => t.RecordSubId).HasMaxLength(100);
        builder.Property(t => t.FieldValue).HasMaxLength(500);

        // Indexes for efficient translation lookups
        builder.HasIndex(t => new { t.TableName, t.FieldName, t.Language });
        builder.HasIndex(t => t.RecordId);
        builder.HasIndex(t => t.NetworkId);

        // Audit fields
        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.ModifiedAt);
    }
}
