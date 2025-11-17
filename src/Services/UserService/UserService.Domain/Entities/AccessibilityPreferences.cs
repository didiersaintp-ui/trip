using System;

namespace UserService.Domain.Entities;

public class AccessibilityPreferences
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }

    // Besoins PMR (Personnes à Mobilité Réduite)
    public bool RequiresWheelchairAccess { get; private set; }
    public bool RequiresElevator { get; private set; }
    public bool RequiresAudioAnnouncements { get; private set; }
    public bool RequiresVisualAnnouncements { get; private set; }
    public bool RequiresLowFloorVehicles { get; private set; }

    // Limitations de mobilité
    public bool HasDifficultyWalking { get; private set; }
    public bool HasDifficultyClimbingStairs { get; private set; }
    public int? MaxStairsCount { get; private set; }

    // Assistance
    public bool RequiresAssistance { get; private set; }
    public string? AssistanceType { get; private set; } // "visual", "hearing", "mobility", "cognitive"

    // Autres besoins
    public bool PrefersWideSeats { get; private set; }
    public bool RequiresServiceAnimal { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation property
    public virtual User User { get; private set; } = null!;

    private AccessibilityPreferences() { }

    public AccessibilityPreferences(Guid userId)
    {
        Id = Guid.NewGuid();
        UserId = userId;

        // Valeurs par défaut (aucun besoin spécifique)
        RequiresWheelchairAccess = false;
        RequiresElevator = false;
        RequiresAudioAnnouncements = false;
        RequiresVisualAnnouncements = false;
        RequiresLowFloorVehicles = false;
        HasDifficultyWalking = false;
        HasDifficultyClimbingStairs = false;
        RequiresAssistance = false;
        PrefersWideSeats = false;
        RequiresServiceAnimal = false;
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(
        bool? requiresWheelchairAccess = null,
        bool? requiresElevator = null,
        bool? requiresAudioAnnouncements = null,
        bool? requiresVisualAnnouncements = null,
        bool? requiresLowFloorVehicles = null,
        bool? hasDifficultyWalking = null,
        bool? hasDifficultyClimbingStairs = null,
        int? maxStairsCount = null,
        bool? requiresAssistance = null,
        string? assistanceType = null,
        bool? prefersWideSeats = null,
        bool? requiresServiceAnimal = null)
    {
        if (requiresWheelchairAccess.HasValue) RequiresWheelchairAccess = requiresWheelchairAccess.Value;
        if (requiresElevator.HasValue) RequiresElevator = requiresElevator.Value;
        if (requiresAudioAnnouncements.HasValue) RequiresAudioAnnouncements = requiresAudioAnnouncements.Value;
        if (requiresVisualAnnouncements.HasValue) RequiresVisualAnnouncements = requiresVisualAnnouncements.Value;
        if (requiresLowFloorVehicles.HasValue) RequiresLowFloorVehicles = requiresLowFloorVehicles.Value;
        if (hasDifficultyWalking.HasValue) HasDifficultyWalking = hasDifficultyWalking.Value;
        if (hasDifficultyClimbingStairs.HasValue) HasDifficultyClimbingStairs = hasDifficultyClimbingStairs.Value;
        MaxStairsCount = maxStairsCount;
        if (requiresAssistance.HasValue) RequiresAssistance = requiresAssistance.Value;
        AssistanceType = assistanceType;
        if (prefersWideSeats.HasValue) PrefersWideSeats = prefersWideSeats.Value;
        if (requiresServiceAnimal.HasValue) RequiresServiceAnimal = requiresServiceAnimal.Value;

        UpdatedAt = DateTime.UtcNow;
    }
}
