using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentService.Domain.Entities;

namespace PaymentService.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core configuration for PaymentIntent entity
/// </summary>
public class PaymentIntentConfiguration : IEntityTypeConfiguration<PaymentIntent>
{
    public void Configure(EntityTypeBuilder<PaymentIntent> builder)
    {
        builder.ToTable("PaymentIntents");

        builder.HasKey(pi => pi.Id);

        builder.Property(pi => pi.Id)
            .ValueGeneratedNever();

        builder.Property(pi => pi.StripePaymentIntentId)
            .HasMaxLength(255)
            .IsRequired();

        // Configure Money value object
        builder.OwnsOne(pi => pi.Amount, money =>
        {
            money.Property(m => m.Amount)
                .HasColumnName("Amount")
                .HasPrecision(18, 2)
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName("Currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        builder.Property(pi => pi.PaymentMethod)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(pi => pi.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(pi => pi.ClientSecret)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(pi => pi.BookingId)
            .IsRequired();

        builder.Property(pi => pi.UserId)
            .IsRequired();

        builder.Property(pi => pi.IdempotencyKey)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(pi => pi.LastError)
            .HasMaxLength(1000);

        // Configure Metadata as JSON
        builder.Property(pi => pi.Metadata)
            .HasColumnType("nvarchar(max)")
            .HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new Dictionary<string, string>());

        builder.Property(pi => pi.CreatedAt)
            .IsRequired();

        builder.Property(pi => pi.UpdatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(pi => pi.StripePaymentIntentId).IsUnique();
        builder.HasIndex(pi => pi.BookingId);
        builder.HasIndex(pi => pi.UserId);
        builder.HasIndex(pi => pi.Status);
    }
}
