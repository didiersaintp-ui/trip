using MediatR;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour désenregistrer un device
/// </summary>
public class UnregisterDeviceCommand : IRequest<UnregisterDeviceResult>
{
    public Guid DeviceId { get; set; }
}

public class UnregisterDeviceResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}
