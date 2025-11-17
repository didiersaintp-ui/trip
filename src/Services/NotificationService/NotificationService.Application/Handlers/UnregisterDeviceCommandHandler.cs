using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class UnregisterDeviceCommandHandler : IRequestHandler<UnregisterDeviceCommand, UnregisterDeviceResult>
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly ILogger<UnregisterDeviceCommandHandler> _logger;

    public UnregisterDeviceCommandHandler(
        IDeviceRepository deviceRepository,
        ILogger<UnregisterDeviceCommandHandler> logger)
    {
        _deviceRepository = deviceRepository;
        _logger = logger;
    }

    public async Task<UnregisterDeviceResult> Handle(UnregisterDeviceCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var device = await _deviceRepository.GetByIdAsync(request.DeviceId, cancellationToken);
            if (device == null)
            {
                return new UnregisterDeviceResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Device not found"
                };
            }

            await _deviceRepository.DeleteAsync(device, cancellationToken);
            await _deviceRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Device {DeviceId} unregistered successfully", request.DeviceId);

            return new UnregisterDeviceResult
            {
                IsSuccess = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unregistering device {DeviceId}", request.DeviceId);
            return new UnregisterDeviceResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
