using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

public sealed class FeedInfoConfiguration : IEntityTypeConfiguration<FeedInfo>
{
    public void Configure(EntityTypeBuilder<FeedInfo> builder)
    {
        builder.ToTable("FeedInfos");

        builder.HasKey(fi => fi.Id);

        builder.Property(fi => fi.PublisherName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(fi => fi.PublisherUrl)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(fi => fi.FeedLang)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(fi => fi.DefaultLang).HasMaxLength(10);
        builder.Property(fi => fi.FeedVersion).HasMaxLength(50);
        builder.Property(fi => fi.FeedContactEmail).HasMaxLength(200);
        builder.Property(fi => fi.FeedContactUrl).HasMaxLength(500);

        builder.Property(fi => fi.FeedStartDate);
        builder.Property(fi => fi.FeedEndDate);

        // Index
        builder.HasIndex(fi => fi.NetworkId);

        // Audit fields
        builder.Property(fi => fi.CreatedAt).IsRequired();
        builder.Property(fi => fi.ModifiedAt);
    }
}
