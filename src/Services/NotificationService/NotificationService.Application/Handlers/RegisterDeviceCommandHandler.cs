using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Events;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.Services;

namespace NotificationService.Application.Handlers;

/// <summary>
/// Handler pour enregistrer un device
/// </summary>
public class RegisterDeviceCommandHandler : IRequestHandler<RegisterDeviceCommand, RegisterDeviceResult>
{
    private readonly IDeviceRepository _deviceRepository;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ILogger<RegisterDeviceCommandHandler> _logger;

    public RegisterDeviceCommandHandler(
        IDeviceRepository deviceRepository,
        IPushNotificationService pushNotificationService,
        ILogger<RegisterDeviceCommandHandler> logger)
    {
        _deviceRepository = deviceRepository;
        _pushNotificationService = pushNotificationService;
        _logger = logger;
    }

    public async Task<RegisterDeviceResult> Handle(RegisterDeviceCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Valider le token
            var isValid = await _pushNotificationService.ValidateTokenAsync(request.Token, request.Platform, cancellationToken);
            if (!isValid)
            {
                return new RegisterDeviceResult
                {
                    DeviceId = Guid.Empty,
                    IsSuccess = false,
                    ErrorMessage = "Invalid device token",
                    IsNewDevice = false
                };
            }

            // Vérifier si le device existe déjà
            var existingDevice = await _deviceRepository.GetByTokenAsync(request.Token, cancellationToken);

            if (existingDevice != null)
            {
                // Mettre à jour le device existant
                existingDevice.UserId = request.UserId;
                existingDevice.DeviceModel = request.DeviceModel;
                existingDevice.OsVersion = request.OsVersion;
                existingDevice.AppVersion = request.AppVersion;
                existingDevice.Language = request.Language;
                existingDevice.Timezone = request.Timezone;
                existingDevice.IsActive = true;
                existingDevice.LastActiveAt = DateTime.UtcNow;

                await _deviceRepository.UpdateAsync(existingDevice, cancellationToken);
                await _deviceRepository.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Device {DeviceId} updated for user {UserId}", existingDevice.Id, request.UserId);

                return new RegisterDeviceResult
                {
                    DeviceId = existingDevice.Id,
                    IsSuccess = true,
                    IsNewDevice = false
                };
            }

            // Créer un nouveau device
            var device = new Device
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Token = request.Token,
                Platform = request.Platform,
                DeviceModel = request.DeviceModel,
                OsVersion = request.OsVersion,
                AppVersion = request.AppVersion,
                Language = request.Language,
                Timezone = request.Timezone,
                IsActive = true,
                RegisteredAt = DateTime.UtcNow,
                LastActiveAt = DateTime.UtcNow,
                Preferences = new DevicePreferences()
            };

            await _deviceRepository.AddAsync(device, cancellationToken);
            await _deviceRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("New device {DeviceId} registered for user {UserId} on platform {Platform}",
                device.Id, request.UserId, request.Platform);

            return new RegisterDeviceResult
            {
                DeviceId = device.Id,
                IsSuccess = true,
                IsNewDevice = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering device for user {UserId}", request.UserId);
            return new RegisterDeviceResult
            {
                DeviceId = Guid.Empty,
                IsSuccess = false,
                ErrorMessage = ex.Message,
                IsNewDevice = false
            };
        }
    }
}
