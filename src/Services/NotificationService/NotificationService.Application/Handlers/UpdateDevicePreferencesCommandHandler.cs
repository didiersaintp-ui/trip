using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class UpdateDevicePreferencesCommandHandler : IRequestHandler<UpdateDevicePreferencesCommand, UpdateDevicePreferencesResult>
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly ILogger<UpdateDevicePreferencesCommandHandler> _logger;

    public UpdateDevicePreferencesCommandHandler(
        IDeviceRepository deviceRepository,
        ILogger<UpdateDevicePreferencesCommandHandler> logger)
    {
        _deviceRepository = deviceRepository;
        _logger = logger;
    }

    public async Task<UpdateDevicePreferencesResult> Handle(UpdateDevicePreferencesCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var device = await _deviceRepository.GetByIdAsync(request.DeviceId, cancellationToken);
            if (device == null)
            {
                return new UpdateDevicePreferencesResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Device not found"
                };
            }

            // Mettre à jour les préférences
            if (request.EnableAlerts.HasValue)
                device.Preferences.EnableAlerts = request.EnableAlerts.Value;
            if (request.EnableReminders.HasValue)
                device.Preferences.EnableReminders = request.EnableReminders.Value;
            if (request.EnablePromotions.HasValue)
                device.Preferences.EnablePromotions = request.EnablePromotions.Value;
            if (request.EnableUpdates.HasValue)
                device.Preferences.EnableUpdates = request.EnableUpdates.Value;
            if (request.EnableConfirmations.HasValue)
                device.Preferences.EnableConfirmations = request.EnableConfirmations.Value;
            if (request.EnableDelayAlerts.HasValue)
                device.Preferences.EnableDelayAlerts = request.EnableDelayAlerts.Value;
            if (request.EnableEmailNotifications.HasValue)
                device.Preferences.EnableEmailNotifications = request.EnableEmailNotifications.Value;
            if (request.QuietHoursStart.HasValue)
                device.Preferences.QuietHoursStart = request.QuietHoursStart.Value;
            if (request.QuietHoursEnd.HasValue)
                device.Preferences.QuietHoursEnd = request.QuietHoursEnd.Value;
            if (request.AllowUrgentDuringQuietHours.HasValue)
                device.Preferences.AllowUrgentDuringQuietHours = request.AllowUrgentDuringQuietHours.Value;

            await _deviceRepository.UpdateAsync(device, cancellationToken);
            await _deviceRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Preferences updated for device {DeviceId}", request.DeviceId);

            return new UpdateDevicePreferencesResult
            {
                IsSuccess = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating preferences for device {DeviceId}", request.DeviceId);
            return new UpdateDevicePreferencesResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
