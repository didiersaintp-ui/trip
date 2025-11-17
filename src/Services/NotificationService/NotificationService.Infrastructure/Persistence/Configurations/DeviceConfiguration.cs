using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationService.Domain.Entities;

namespace NotificationService.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configuration EF Core pour Device
/// </summary>
public class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .IsRequired();

        builder.Property(d => d.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(d => d.Token)
            .HasColumnName("token")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(d => d.Platform)
            .HasColumnName("platform")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(d => d.DeviceModel)
            .HasColumnName("device_model")
            .HasMaxLength(100);

        builder.Property(d => d.OsVersion)
            .HasColumnName("os_version")
            .HasMaxLength(50);

        builder.Property(d => d.AppVersion)
            .HasColumnName("app_version")
            .HasMaxLength(50);

        builder.Property(d => d.Language)
            .HasColumnName("language")
            .HasMaxLength(2)
            .IsRequired();

        builder.Property(d => d.Timezone)
            .HasColumnName("timezone")
            .HasMaxLength(100);

        builder.Property(d => d.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true);

        builder.Property(d => d.RegisteredAt)
            .HasColumnName("registered_at")
            .IsRequired();

        builder.Property(d => d.LastActiveAt)
            .HasColumnName("last_active_at")
            .IsRequired();

        builder.Property(d => d.Metadata)
            .HasColumnName("metadata")
            .HasColumnType("jsonb");

        // Owned type pour DevicePreferences
        builder.OwnsOne(d => d.Preferences, prefs =>
        {
            prefs.Property(p => p.EnableAlerts)
                .HasColumnName("pref_enable_alerts")
                .HasDefaultValue(true);

            prefs.Property(p => p.EnableReminders)
                .HasColumnName("pref_enable_reminders")
                .HasDefaultValue(true);

            prefs.Property(p => p.EnablePromotions)
                .HasColumnName("pref_enable_promotions")
                .HasDefaultValue(true);

            prefs.Property(p => p.EnableUpdates)
                .HasColumnName("pref_enable_updates")
                .HasDefaultValue(true);

            prefs.Property(p => p.EnableConfirmations)
                .HasColumnName("pref_enable_confirmations")
                .HasDefaultValue(true);

            prefs.Property(p => p.EnableDelayAlerts)
                .HasColumnName("pref_enable_delay_alerts")
                .HasDefaultValue(true);

            prefs.Property(p => p.EnableEmailNotifications)
                .HasColumnName("pref_enable_email_notifications")
                .HasDefaultValue(false);

            prefs.Property(p => p.QuietHoursStart)
                .HasColumnName("pref_quiet_hours_start");

            prefs.Property(p => p.QuietHoursEnd)
                .HasColumnName("pref_quiet_hours_end");

            prefs.Property(p => p.AllowUrgentDuringQuietHours)
                .HasColumnName("pref_allow_urgent_during_quiet_hours")
                .HasDefaultValue(true);
        });

        // Indexes
        builder.HasIndex(d => d.UserId)
            .HasDatabaseName("ix_devices_user_id");

        builder.HasIndex(d => d.Token)
            .IsUnique()
            .HasDatabaseName("ix_devices_token");

        builder.HasIndex(d => new { d.UserId, d.IsActive })
            .HasDatabaseName("ix_devices_user_active");

        builder.HasIndex(d => d.LastActiveAt)
            .HasDatabaseName("ix_devices_last_active");
    }
}
