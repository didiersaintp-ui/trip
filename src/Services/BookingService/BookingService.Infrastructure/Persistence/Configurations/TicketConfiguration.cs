using BookingService.Domain.Entities;
using BookingService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingService.Infrastructure.Persistence.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.TicketNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(t => t.TicketNumber)
            .IsUnique();

        builder.Property(t => t.IsActivated)
            .IsRequired();

        builder.Property(t => t.ValidFrom)
            .IsRequired();

        builder.Property(t => t.ValidUntil)
            .IsRequired();

        builder.Property(t => t.IssuedAt)
            .IsRequired();

        builder.Property(t => t.AppleWalletPassId)
            .HasMaxLength(100);

        builder.Property(t => t.GoogleWalletPassId)
            .HasMaxLength(100);

        // Owned type for QrCode value object
        builder.OwnsOne(t => t.QrCode, qr =>
        {
            qr.Property(q => q.Value)
                .IsRequired()
                .HasMaxLength(500)
                .HasColumnName("QrCodeValue");

            qr.Property(q => q.GeneratedAt)
                .IsRequired()
                .HasColumnName("QrCodeGeneratedAt");

            qr.Property(q => q.ExpiresAt)
                .IsRequired()
                .HasColumnName("QrCodeExpiresAt");
        });

        builder.HasIndex(t => t.BookingId);
        builder.HasIndex(t => t.PassengerId);

        // Relationship with Passenger
        builder.HasOne(typeof(Passenger))
            .WithMany()
            .HasForeignKey(nameof(Ticket.PassengerId))
            .OnDelete(DeleteBehavior.Restrict);
    }
}
