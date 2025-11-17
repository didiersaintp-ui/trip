using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationService.Domain.Entities;

namespace NotificationService.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configuration EF Core pour Subscription
/// </summary>
public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .IsRequired();

        builder.Property(s => s.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(s => s.Type)
            .HasColumnName("type")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.ResourceId)
            .HasColumnName("resource_id")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.ResourceName)
            .HasColumnName("resource_name")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(s => s.Metadata)
            .HasColumnName("metadata")
            .HasColumnType("jsonb");

        builder.Property(s => s.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true);

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(s => s.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(s => s.ExpiresAt)
            .HasColumnName("expires_at");

        // Owned type pour SubscriptionFilters
        builder.OwnsOne(s => s.Filters, filters =>
        {
            filters.Property(f => f.ReceiveDisruptionAlerts)
                .HasColumnName("filter_receive_disruption_alerts")
                .HasDefaultValue(true);

            filters.Property(f => f.ReceiveDelayAlerts)
                .HasColumnName("filter_receive_delay_alerts")
                .HasDefaultValue(true);

            filters.Property(f => f.MinDelayThresholdMinutes)
                .HasColumnName("filter_min_delay_threshold_minutes")
                .HasDefaultValue(5);

            filters.Property(f => f.ReceiveScheduleChanges)
                .HasColumnName("filter_receive_schedule_changes")
                .HasDefaultValue(true);

            filters.Property(f => f.ReceivePlannedWorks)
                .HasColumnName("filter_receive_planned_works")
                .HasDefaultValue(false);

            filters.Property(f => f.ActiveDaysOfWeek)
                .HasColumnName("filter_active_days_of_week")
                .HasColumnType("jsonb");

            filters.Property(f => f.ActiveHoursStart)
                .HasColumnName("filter_active_hours_start");

            filters.Property(f => f.ActiveHoursEnd)
                .HasColumnName("filter_active_hours_end");
        });

        // Indexes
        builder.HasIndex(s => s.UserId)
            .HasDatabaseName("ix_subscriptions_user_id");

        builder.HasIndex(s => s.ResourceId)
            .HasDatabaseName("ix_subscriptions_resource_id");

        builder.HasIndex(s => new { s.UserId, s.ResourceId })
            .IsUnique()
            .HasDatabaseName("ix_subscriptions_user_resource");

        builder.HasIndex(s => new { s.IsActive, s.Type })
            .HasDatabaseName("ix_subscriptions_active_type");
    }
}
