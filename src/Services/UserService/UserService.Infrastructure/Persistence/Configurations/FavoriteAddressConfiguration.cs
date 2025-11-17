using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UserService.Domain.Entities;

namespace UserService.Infrastructure.Persistence.Configurations;

public class FavoriteAddressConfiguration : IEntityTypeConfiguration<FavoriteAddress>
{
    public void Configure(EntityTypeBuilder<FavoriteAddress> builder)
    {
        builder.ToTable("FavoriteAddresses");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.UserId)
            .IsRequired();

        builder.Property(f => f.Label)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.Address)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(f => f.Latitude)
            .IsRequired();

        builder.Property(f => f.Longitude)
            .IsRequired();

        builder.Property(f => f.AdditionalInfo)
            .HasMaxLength(500);

        builder.Property(f => f.CreatedAt)
            .IsRequired();

        builder.Property(f => f.UpdatedAt);

        builder.HasIndex(f => f.UserId);
    }
}
