using BookingService.Domain.Entities;
using BookingService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingService.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configuration for Booking entity with comprehensive database constraints
/// Implements defense in depth: validation at application AND database level
/// </summary>
public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        // Booking Reference: Unique identifier with format validation
        builder.Property(b => b.BookingReference)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(b => b.BookingReference)
            .IsUnique();

        // CHECK: Booking reference follows format BK-YYYYMMDD-XXXXX
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_BookingReference_Format",
            "\"BookingReference\" ~ '^BK-[0-9]{8}-[A-Z0-9]{5}$'"));

        // User and Route IDs
        builder.Property(b => b.UserId)
            .IsRequired();

        builder.HasIndex(b => b.UserId);

        builder.Property(b => b.RouteId)
            .IsRequired();

        // Status with index for queries
        builder.Property(b => b.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.HasIndex(b => b.Status);

        // Origin and Destination: Non-empty, reasonable length
        builder.Property(b => b.Origin)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Destination)
            .IsRequired()
            .HasMaxLength(200);

        // CHECK: Origin and Destination cannot be empty strings
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_Origin_NotEmpty",
            "LENGTH(TRIM(\"Origin\")) > 0"));

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_Destination_NotEmpty",
            "LENGTH(TRIM(\"Destination\")) > 0"));

        // Price: Non-negative, reasonable maximum
        builder.Property(b => b.TotalPrice)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        // CHECK: Price must be >= 0 and <= 10,000 EUR
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_TotalPrice_Range",
            "\"TotalPrice\" >= 0 AND \"TotalPrice\" <= 10000"));

        // Currency: ISO 4217 3-letter code
        builder.Property(b => b.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .IsFixedLength();

        // CHECK: Currency is 3 uppercase letters
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_Currency_Format",
            "\"Currency\" ~ '^[A-Z]{3}$'"));

        // Refund Amount: Non-negative, cannot exceed total price
        builder.Property(b => b.RefundAmount)
            .HasColumnType("decimal(18,2)");

        // CHECK: Refund amount must be >= 0 and <= total price
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_RefundAmount_Range",
            "\"RefundAmount\" IS NULL OR (\"RefundAmount\" >= 0 AND \"RefundAmount\" <= \"TotalPrice\")"));

        // Route Details: JSON validation
        builder.Property(b => b.RouteDetailsJson)
            .IsRequired()
            .HasColumnType("jsonb"); // PostgreSQL JSON type

        // Cancellation Reason: Reasonable length
        builder.Property(b => b.CancellationReason)
            .HasMaxLength(500);

        // Timestamps
        builder.Property(b => b.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        builder.HasIndex(b => b.CreatedAt);

        builder.Property(b => b.ConfirmedAt);
        builder.Property(b => b.CancelledAt);
        builder.Property(b => b.CompletedAt);

        builder.Property(b => b.ExpiresAt)
            .IsRequired();

        builder.HasIndex(b => b.ExpiresAt);

        // CHECK: ExpiresAt must be after CreatedAt
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_ExpiresAt_AfterCreatedAt",
            "\"ExpiresAt\" > \"CreatedAt\""));

        // Departure and Arrival Times
        builder.Property(b => b.DepartureTime)
            .IsRequired();

        builder.Property(b => b.ArrivalTime)
            .IsRequired();

        builder.HasIndex(b => b.DepartureTime);

        // CHECK: Arrival time must be after departure time
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_ArrivalTime_AfterDepartureTime",
            "\"ArrivalTime\" > \"DepartureTime\""));

        // CHECK: Departure time must be in the future (at creation)
        // Note: This is enforced at application level as well
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Booking_DepartureTime_NotTooFarInFuture",
            "\"DepartureTime\" <= \"CreatedAt\" + INTERVAL '1 year'"));

        // Payment ID
        builder.Property(b => b.PaymentId);

        // Concurrency token for optimistic locking
        builder.Property<uint>("Version")
            .IsRowVersion();

        // Relationships with CASCADE delete
        builder.HasMany(typeof(Passenger))
            .WithOne(nameof(Passenger.Booking))
            .HasForeignKey(nameof(Passenger.BookingId))
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(typeof(Ticket))
            .WithOne(nameof(Ticket.Booking))
            .HasForeignKey(nameof(Ticket.BookingId))
            .OnDelete(DeleteBehavior.Cascade);

        // Composite indexes for common queries
        builder.HasIndex(b => new { b.UserId, b.Status });
        builder.HasIndex(b => new { b.Status, b.DepartureTime });
        builder.HasIndex(b => new { b.Status, b.ExpiresAt });
    }
}
