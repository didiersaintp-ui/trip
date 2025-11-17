using System.Collections.Generic;

namespace UserService.Application.DTOs;

public record UserPreferencesDto(
    List<string> PreferredTransportModes,
    List<string> ExcludedTransportModes,
    string OptimizationCriteria,
    int MaxWalkingDistanceMeters,
    string WalkingSpeed,
    bool AvoidTransfers,
    int MaxTransfers,
    bool PreferDirectRoutes,
    bool EnablePushNotifications,
    bool EnableEmailNotifications,
    bool EnableSmsNotifications,
    bool NotifyDelays,
    bool NotifyAlternativeRoutes,
    string PreferredLanguage,
    string PreferredCurrency);
