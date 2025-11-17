using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class CalendarConfiguration : IEntityTypeConfiguration<Calendar>
{
    public void Configure(EntityTypeBuilder<Calendar> builder)
    {
        builder.ToTable("Calendars");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.ServiceId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Monday).IsRequired();
        builder.Property(c => c.Tuesday).IsRequired();
        builder.Property(c => c.Wednesday).IsRequired();
        builder.Property(c => c.Thursday).IsRequired();
        builder.Property(c => c.Friday).IsRequired();
        builder.Property(c => c.Saturday).IsRequired();
        builder.Property(c => c.Sunday).IsRequired();

        builder.Property(c => c.StartDate).IsRequired();
        builder.Property(c => c.EndDate).IsRequired();

        // Index on service_id for fast lookups
        builder.HasIndex(c => c.ServiceId);
        builder.HasIndex(c => c.NetworkId);
        builder.HasIndex(c => new { c.NetworkId, c.ServiceId });

        // Audit fields
        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.ModifiedAt);
    }
}
