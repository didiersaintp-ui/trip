using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationService.Domain.Entities;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configuration EF Core pour Notification
/// </summary>
public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Id)
            .HasColumnName("id")
            .IsRequired();

        builder.Property(n => n.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(n => n.DeviceId)
            .HasColumnName("device_id");

        builder.Property(n => n.Type)
            .HasColumnName("type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(n => n.Priority)
            .HasColumnName("priority")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(n => n.Title)
            .HasColumnName("title")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(n => n.Body)
            .HasColumnName("body")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(n => n.Data)
            .HasColumnName("data")
            .HasColumnType("jsonb");

        builder.Property(n => n.ImageUrl)
            .HasColumnName("image_url")
            .HasMaxLength(500);

        builder.Property(n => n.ActionUrl)
            .HasColumnName("action_url")
            .HasMaxLength(500);

        builder.Property(n => n.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(n => n.ErrorMessage)
            .HasColumnName("error_message")
            .HasMaxLength(500);

        builder.Property(n => n.RetryCount)
            .HasColumnName("retry_count")
            .HasDefaultValue(0);

        builder.Property(n => n.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(n => n.SentAt)
            .HasColumnName("sent_at");

        builder.Property(n => n.DeliveredAt)
            .HasColumnName("delivered_at");

        builder.Property(n => n.ClickedAt)
            .HasColumnName("clicked_at");

        builder.Property(n => n.ExpiresAt)
            .HasColumnName("expires_at");

        builder.Property(n => n.ExternalId)
            .HasColumnName("external_id")
            .HasMaxLength(200);

        builder.Property(n => n.Language)
            .HasColumnName("language")
            .HasMaxLength(2)
            .IsRequired();

        builder.Property(n => n.IsSilent)
            .HasColumnName("is_silent")
            .HasDefaultValue(false);

        builder.Property(n => n.BadgeCount)
            .HasColumnName("badge_count");

        builder.Property(n => n.Sound)
            .HasColumnName("sound")
            .HasMaxLength(100);

        builder.Property(n => n.CampaignId)
            .HasColumnName("campaign_id")
            .HasMaxLength(100);

        builder.Property(n => n.Tags)
            .HasColumnName("tags")
            .HasColumnType("jsonb");

        // Indexes
        builder.HasIndex(n => n.UserId)
            .HasDatabaseName("ix_notifications_user_id");

        builder.HasIndex(n => n.Status)
            .HasDatabaseName("ix_notifications_status");

        builder.HasIndex(n => n.CreatedAt)
            .HasDatabaseName("ix_notifications_created_at");

        builder.HasIndex(n => n.CampaignId)
            .HasDatabaseName("ix_notifications_campaign_id");

        builder.HasIndex(n => new { n.UserId, n.CreatedAt })
            .HasDatabaseName("ix_notifications_user_created");
    }
}
