using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class FareAttributeConfiguration : IEntityTypeConfiguration<FareAttribute>
{
    public void Configure(EntityTypeBuilder<FareAttribute> builder)
    {
        builder.ToTable("FareAttributes");

        builder.HasKey(fa => fa.Id);

        builder.Property(fa => fa.FareId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(fa => fa.Price)
            .IsRequired()
            .HasPrecision(10, 2);

        builder.Property(fa => fa.CurrencyType)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(fa => fa.PaymentMethod).IsRequired();
        builder.Property(fa => fa.Transfers);
        builder.Property(fa => fa.TransferDuration);

        // Indexes
        builder.HasIndex(fa => fa.FareId);
        builder.HasIndex(fa => fa.NetworkId);

        // Audit fields
        builder.Property(fa => fa.CreatedAt).IsRequired();
        builder.Property(fa => fa.ModifiedAt);
    }
}
