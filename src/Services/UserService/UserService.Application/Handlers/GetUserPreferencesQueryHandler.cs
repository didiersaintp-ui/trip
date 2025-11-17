using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.DTOs;
using UserService.Application.Queries;
using UserService.Domain.Entities;
using UserService.Domain.Repositories;

namespace UserService.Application.Handlers;

public class GetUserPreferencesQueryHandler : IRequestHandler<GetUserPreferencesQuery, UserPreferencesDto>
{
    private readonly IUserRepository _userRepository;

    public GetUserPreferencesQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserPreferencesDto> Handle(GetUserPreferencesQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new Exception("User not found");

        // If preferences don't exist, create default ones
        if (user.Preferences == null)
        {
            var newPreferences = new UserPreferences(user.Id);
            user.SetPreferences(newPreferences);
            await _userRepository.UpdateAsync(user, cancellationToken);
        }

        var prefs = user.Preferences!;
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
