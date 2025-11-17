using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class CalendarDateConfiguration : IEntityTypeConfiguration<CalendarDate>
{
    public void Configure(EntityTypeBuilder<CalendarDate> builder)
    {
        builder.ToTable("CalendarDates");

        builder.HasKey(cd => cd.Id);

        builder.Property(cd => cd.ServiceId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(cd => cd.Date).IsRequired();
        builder.Property(cd => cd.ExceptionType).IsRequired();

        // Indexes for fast lookups
        builder.HasIndex(cd => cd.ServiceId);
        builder.HasIndex(cd => cd.Date);
        builder.HasIndex(cd => new { cd.ServiceId, cd.Date });
        builder.HasIndex(cd => cd.NetworkId);

        // Audit fields
        builder.Property(cd => cd.CreatedAt).IsRequired();
        builder.Property(cd => cd.ModifiedAt);
    }
}
