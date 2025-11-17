namespace UserService.Application.DTOs;

public record AccessibilityPreferencesDto(
    bool RequiresWheelchairAccess,
    bool RequiresElevator,
    bool RequiresAudioAnnouncements,
    bool RequiresVisualAnnouncements,
    bool RequiresLowFloorVehicles,
    bool HasDifficultyWalking,
    bool HasDifficultyClimbingStairs,
    int? MaxStairsCount,
    bool RequiresAssistance,
    string? AssistanceType,
    bool PrefersWideSeats,
    bool RequiresServiceAnimal);
