using GeocodingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace GeocodingService.Infrastructure.Persistence;

public class GeocodingDbContext : DbContext
{
    public GeocodingDbContext(DbContextOptions<GeocodingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Address> Addresses { get; set; } = null!;
    public DbSet<Place> Places { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuration de l'entité Address
        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("addresses");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.FormattedAddress)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(e => e.Source)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Type)
                .IsRequired()
                .HasMaxLength(50);

            // Configuration PostGIS pour la géométrie
            entity.Property(e => e.Location)
                .HasColumnType("geometry (point, 4326)")
                .IsRequired();

            entity.Property(e => e.BoundingBox)
                .HasColumnType("geometry (polygon, 4326)");

            // Index spatial pour les requêtes géographiques
            entity.HasIndex(e => e.Location)
                .HasMethod("gist");

            // Index pour les recherches textuelles
            entity.HasIndex(e => e.City);
            entity.HasIndex(e => e.PostalCode);
            entity.HasIndex(e => e.FormattedAddress);

            // Index composite pour le cache
            entity.HasIndex(e => new { e.City, e.PostalCode, e.Street });
        });

        // Configuration de l'entité Place
        modelBuilder.Entity<Place>(entity =>
        {
            entity.ToTable("places");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Category)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.Source)
                .IsRequired()
                .HasMaxLength(50);

            // Configuration PostGIS
            entity.Property(e => e.Location)
                .HasColumnType("geometry (point, 4326)")
                .IsRequired();

            entity.Property(e => e.BoundingBox)
                .HasColumnType("geometry (polygon, 4326)");

            // Stockage des tags comme JSON
            entity.Property(e => e.Tags)
                .HasColumnType("jsonb");

            // Index spatial
            entity.HasIndex(e => e.Location)
                .HasMethod("gist");

            // Index pour les recherches
            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => new { e.Category, e.City });
            entity.HasIndex(e => e.OsmId);
        });
    }
}
