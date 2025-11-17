using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class AttributionConfiguration : IEntityTypeConfiguration<Attribution>
{
    public void Configure(EntityTypeBuilder<Attribution> builder)
    {
        builder.ToTable("Attributions");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.AttributionId).HasMaxLength(100);

        builder.Property(a => a.OrganizationName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.IsProducer);
        builder.Property(a => a.IsOperator);
        builder.Property(a => a.IsAuthority);

        builder.Property(a => a.OrganizationUrl).HasMaxLength(500);
        builder.Property(a => a.OrganizationEmail).HasMaxLength(200);
        builder.Property(a => a.OrganizationPhone).HasMaxLength(50);

        // Indexes
        builder.HasIndex(a => a.NetworkId);
        builder.HasIndex(a => a.AgencyId);
        builder.HasIndex(a => a.RouteId);
        builder.HasIndex(a => a.TripId);

        // Audit fields
        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.ModifiedAt);
    }
}
