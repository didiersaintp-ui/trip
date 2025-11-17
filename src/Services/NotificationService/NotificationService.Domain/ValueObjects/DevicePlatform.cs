namespace NotificationService.Domain.ValueObjects;

/// <summary>
/// Plateforme du device
/// </summary>
public enum DevicePlatform
{
    /// <summary>
    /// iOS (iPhone, iPad)
    /// </summary>
    iOS = 1,

    /// <summary>
    /// Android
    /// </summary>
    Android = 2,

    /// <summary>
    /// Web (PWA, navigateur)
    /// </summary>
    Web = 3,

    /// <summary>
    /// Huawei Mobile Services
    /// </summary>
    Huawei = 4
}
