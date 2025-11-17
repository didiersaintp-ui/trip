using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.Commands;
using UserService.Application.DTOs;
using UserService.Domain.Entities;
using UserService.Domain.Repositories;

namespace UserService.Application.Handlers;

public class UpdatePreferencesCommandHandler : IRequestHandler<UpdatePreferencesCommand, UserPreferencesDto>
{
    private readonly IUserRepository _userRepository;

    public UpdatePreferencesCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserPreferencesDto> Handle(UpdatePreferencesCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new Exception("User not found");

        // If preferences don't exist, create them
        if (user.Preferences == null)
        {
            var newPreferences = new UserPreferences(user.Id);
            user.SetPreferences(newPreferences);
        }

        // Update preferences
        user.Preferences!.Update(
            request.PreferredTransportModes,
            request.ExcludedTransportModes,
            request.OptimizationCriteria,
            request.MaxWalkingDistanceMeters,
            request.WalkingSpeed,
            request.AvoidTransfers,
            request.MaxTransfers,
            request.PreferDirectRoutes,
            request.EnablePushNotifications,
            request.EnableEmailNotifications,
            request.EnableSmsNotifications,
            request.NotifyDelays,
            request.NotifyAlternativeRoutes,
            request.PreferredLanguage,
            request.PreferredCurrency);

        await _userRepository.UpdateAsync(user, cancellationToken);

        var prefs = user.Preferences;
        return new UserPreferencesDto(
            prefs.PreferredTransportModes,
            prefs.ExcludedTransportModes,
            prefs.OptimizationCriteria,
            prefs.MaxWalkingDistanceMeters,
            prefs.WalkingSpeed,
            prefs.AvoidTransfers,
            prefs.MaxTransfers,
            prefs.PreferDirectRoutes,
            prefs.EnablePushNotifications,
            prefs.EnableEmailNotifications,
            prefs.EnableSmsNotifications,
            prefs.NotifyDelays,
            prefs.NotifyAlternativeRoutes,
            prefs.PreferredLanguage,
            prefs.PreferredCurrency);
    }
}
