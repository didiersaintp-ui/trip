using BookingService.Domain.Entities;
using BookingService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingService.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BookingReference)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(b => b.BookingReference)
            .IsUnique();

        builder.Property(b => b.UserId)
            .IsRequired();

        builder.HasIndex(b => b.UserId);

        builder.Property(b => b.RouteId)
            .IsRequired();

        builder.Property(b => b.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.HasIndex(b => b.Status);

        builder.Property(b => b.Origin)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Destination)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.TotalPrice)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(b => b.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(b => b.RefundAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(b => b.RouteDetailsJson)
            .IsRequired()
            .HasColumnType("jsonb"); // PostgreSQL JSON type

        builder.Property(b => b.CancellationReason)
            .HasMaxLength(500);

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        builder.HasIndex(b => b.CreatedAt);

        builder.Property(b => b.ExpiresAt)
            .IsRequired();

        builder.HasIndex(b => b.ExpiresAt);

        // Relationships
        builder.HasMany(typeof(Passenger))
            .WithOne(nameof(Passenger.Booking))
            .HasForeignKey(nameof(Passenger.BookingId))
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(typeof(Ticket))
            .WithOne(nameof(Ticket.Booking))
            .HasForeignKey(nameof(Ticket.BookingId))
            .OnDelete(DeleteBehavior.Cascade);
    }
}
