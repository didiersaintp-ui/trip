using MediatR;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour enregistrer un device
/// </summary>
public class RegisterDeviceCommand : IRequest<RegisterDeviceResult>
{
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DevicePlatform Platform { get; set; }
    public string? DeviceModel { get; set; }
    public string? OsVersion { get; set; }
    public string? AppVersion { get; set; }
    public string Language { get; set; } = "fr";
    public string? Timezone { get; set; }
}

public class RegisterDeviceResult
{
    public Guid DeviceId { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public bool IsNewDevice { get; set; }
}
