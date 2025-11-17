using System;
using System.Collections.Generic;

namespace UserService.Domain.Entities;

public class UserPreferences
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }

    // Préférences de modes de transport
    public List<string> PreferredTransportModes { get; private set; }
    public List<string> ExcludedTransportModes { get; private set; }

    // Critères d'optimisation
    public string OptimizationCriteria { get; private set; } // "fastest", "cheapest", "balanced", "eco_friendly"

    // Préférences de marche
    public int MaxWalkingDistanceMeters { get; private set; }
    public string WalkingSpeed { get; private set; } // "slow", "normal", "fast"

    // Préférences générales
    public bool AvoidTransfers { get; private set; }
    public int MaxTransfers { get; private set; }
    public bool PreferDirectRoutes { get; private set; }

    // Notifications
    public bool EnablePushNotifications { get; private set; }
    public bool EnableEmailNotifications { get; private set; }
    public bool EnableSmsNotifications { get; private set; }
    public bool NotifyDelays { get; private set; }
    public bool NotifyAlternativeRoutes { get; private set; }

    // Langue et localisation
    public string PreferredLanguage { get; private set; }
    public string PreferredCurrency { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation property
    public virtual User User { get; private set; } = null!;

    private UserPreferences()
    {
        PreferredTransportModes = new List<string>();
        ExcludedTransportModes = new List<string>();
    }

    public UserPreferences(Guid userId)
    {
        Id = Guid.NewGuid();
        UserId = userId;

        // Valeurs par défaut
        PreferredTransportModes = new List<string> { "bus", "metro", "train", "tram" };
        ExcludedTransportModes = new List<string>();
        OptimizationCriteria = "balanced";
        MaxWalkingDistanceMeters = 1000;
        WalkingSpeed = "normal";
        AvoidTransfers = false;
        MaxTransfers = 3;
        PreferDirectRoutes = false;
        EnablePushNotifications = true;
        EnableEmailNotifications = true;
        EnableSmsNotifications = false;
        NotifyDelays = true;
        NotifyAlternativeRoutes = true;
        PreferredLanguage = "fr-FR";
        PreferredCurrency = "EUR";
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(
        List<string>? preferredTransportModes = null,
        List<string>? excludedTransportModes = null,
        string? optimizationCriteria = null,
        int? maxWalkingDistanceMeters = null,
        string? walkingSpeed = null,
        bool? avoidTransfers = null,
        int? maxTransfers = null,
        bool? preferDirectRoutes = null,
        bool? enablePushNotifications = null,
        bool? enableEmailNotifications = null,
        bool? enableSmsNotifications = null,
        bool? notifyDelays = null,
        bool? notifyAlternativeRoutes = null,
        string? preferredLanguage = null,
        string? preferredCurrency = null)
    {
        if (preferredTransportModes != null) PreferredTransportModes = preferredTransportModes;
        if (excludedTransportModes != null) ExcludedTransportModes = excludedTransportModes;
        if (optimizationCriteria != null) OptimizationCriteria = optimizationCriteria;
        if (maxWalkingDistanceMeters.HasValue) MaxWalkingDistanceMeters = maxWalkingDistanceMeters.Value;
        if (walkingSpeed != null) WalkingSpeed = walkingSpeed;
        if (avoidTransfers.HasValue) AvoidTransfers = avoidTransfers.Value;
        if (maxTransfers.HasValue) MaxTransfers = maxTransfers.Value;
        if (preferDirectRoutes.HasValue) PreferDirectRoutes = preferDirectRoutes.Value;
        if (enablePushNotifications.HasValue) EnablePushNotifications = enablePushNotifications.Value;
        if (enableEmailNotifications.HasValue) EnableEmailNotifications = enableEmailNotifications.Value;
        if (enableSmsNotifications.HasValue) EnableSmsNotifications = enableSmsNotifications.Value;
        if (notifyDelays.HasValue) NotifyDelays = notifyDelays.Value;
        if (notifyAlternativeRoutes.HasValue) NotifyAlternativeRoutes = notifyAlternativeRoutes.Value;
        if (preferredLanguage != null) PreferredLanguage = preferredLanguage;
        if (preferredCurrency != null) PreferredCurrency = preferredCurrency;

        UpdatedAt = DateTime.UtcNow;
    }
}
