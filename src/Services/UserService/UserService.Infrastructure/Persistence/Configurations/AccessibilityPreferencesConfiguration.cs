using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UserService.Domain.Entities;

namespace UserService.Infrastructure.Persistence.Configurations;

public class AccessibilityPreferencesConfiguration : IEntityTypeConfiguration<AccessibilityPreferences>
{
    public void Configure(EntityTypeBuilder<AccessibilityPreferences> builder)
    {
        builder.ToTable("AccessibilityPreferences");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.UserId)
            .IsRequired();

        builder.HasIndex(a => a.UserId)
            .IsUnique();

        builder.Property(a => a.RequiresWheelchairAccess)
            .IsRequired();

        builder.Property(a => a.RequiresElevator)
            .IsRequired();

        builder.Property(a => a.RequiresAudioAnnouncements)
            .IsRequired();

        builder.Property(a => a.RequiresVisualAnnouncements)
            .IsRequired();

        builder.Property(a => a.RequiresLowFloorVehicles)
            .IsRequired();

        builder.Property(a => a.HasDifficultyWalking)
            .IsRequired();

        builder.Property(a => a.HasDifficultyClimbingStairs)
            .IsRequired();

        builder.Property(a => a.MaxStairsCount);

        builder.Property(a => a.RequiresAssistance)
            .IsRequired();

        builder.Property(a => a.AssistanceType)
            .HasMaxLength(50);

        builder.Property(a => a.PrefersWideSeats)
            .IsRequired();

        builder.Property(a => a.RequiresServiceAnimal)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.Property(a => a.UpdatedAt);
    }
}
