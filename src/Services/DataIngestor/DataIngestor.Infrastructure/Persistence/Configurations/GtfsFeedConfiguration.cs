using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for GtfsFeed
/// </summary>
public sealed class GtfsFeedConfiguration : IEntityTypeConfiguration<GtfsFeed>
{
    public void Configure(EntityTypeBuilder<GtfsFeed> builder)
    {
        builder.ToTable("gtfs_feeds");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        builder.Property(x => x.FeedUrl)
            .HasColumnName("feed_url")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.CountryCode)
            .HasColumnName("country_code")
            .HasMaxLength(2);

        builder.Property(x => x.Region)
            .HasColumnName("region")
            .HasMaxLength(100);

        builder.Property(x => x.ExternalId)
            .HasColumnName("external_id")
            .HasMaxLength(200);

        builder.Property(x => x.License)
            .HasColumnName("license")
            .HasMaxLength(500);

        builder.Property(x => x.LastImportedAt)
            .HasColumnName("last_imported_at");

        builder.Property(x => x.LastImportAttemptAt)
            .HasColumnName("last_import_attempt_at");

        builder.Property(x => x.LastImportError)
            .HasColumnName("last_import_error")
            .HasMaxLength(2000);

        builder.Property(x => x.FailureCount)
            .HasColumnName("failure_count")
            .IsRequired();

        builder.Property(x => x.AutoSyncEnabled)
            .HasColumnName("auto_sync_enabled")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .HasMaxLength(200);

        builder.Property(x => x.UpdatedBy)
            .HasColumnName("updated_by")
            .HasMaxLength(200);

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .IsRequired();

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Property(x => x.DeletedBy)
            .HasColumnName("deleted_by")
            .HasMaxLength(200);

        builder.Property(x => x.RowVersion)
            .HasColumnName("row_version")
            .IsRowVersion();

        // Indexes
        builder.HasIndex(x => x.ExternalId)
            .HasDatabaseName("ix_gtfs_feeds_external_id");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("ix_gtfs_feeds_status");

        builder.HasIndex(x => x.CountryCode)
            .HasDatabaseName("ix_gtfs_feeds_country_code");

        builder.HasIndex(x => x.FeedUrl)
            .IsUnique()
            .HasDatabaseName("ix_gtfs_feeds_feed_url");

        // Ignore domain events
        builder.Ignore(x => x.DomainEvents);
    }
}
