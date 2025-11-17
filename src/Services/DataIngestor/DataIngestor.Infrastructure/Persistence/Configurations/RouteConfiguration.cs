using DataIngestor.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DataIngestor.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework configuration for Route
/// </summary>
public sealed class RouteConfiguration : IEntityTypeConfiguration<Route>
{
    public void Configure(EntityTypeBuilder<Route> builder)
    {
        builder.ToTable("routes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.NetworkId)
            .HasColumnName("network_id")
            .IsRequired();

        builder.Property(x => x.AgencyId)
            .HasColumnName("agency_id");

        builder.Property(x => x.RouteId)
            .HasColumnName("route_id")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.ShortName)
            .HasColumnName("short_name")
            .HasMaxLength(50);

        builder.Property(x => x.LongName)
            .HasColumnName("long_name")
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1000);

        builder.Property(x => x.Type)
            .HasColumnName("type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Url)
            .HasColumnName("url")
            .HasMaxLength(500);

        builder.Property(x => x.Color)
            .HasColumnName("color")
            .HasMaxLength(6);

        builder.Property(x => x.TextColor)
            .HasColumnName("text_color")
            .HasMaxLength(6);

        builder.Property(x => x.SortOrder)
            .HasColumnName("sort_order");

        builder.Property(x => x.ContinuousPickup)
            .HasColumnName("continuous_pickup")
            .IsRequired();

        builder.Property(x => x.ContinuousDropOff)
            .HasColumnName("continuous_drop_off")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted")
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .HasColumnName("row_version")
            .IsRowVersion();

        // Relationships
        builder.HasMany(x => x.Trips)
            .WithOne()
            .HasForeignKey(t => t.RouteId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(x => new { x.NetworkId, x.RouteId })
            .IsUnique()
            .HasDatabaseName("ix_routes_network_route_id");

        builder.HasIndex(x => x.Type)
            .HasDatabaseName("ix_routes_type");
    }
}
