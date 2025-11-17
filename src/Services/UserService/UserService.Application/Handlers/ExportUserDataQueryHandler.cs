using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.Queries;
using UserService.Domain.Repositories;

namespace UserService.Application.Handlers;

public class ExportUserDataQueryHandler : IRequestHandler<ExportUserDataQuery, string>
{
    private readonly IUserRepository _userRepository;

    public ExportUserDataQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<string> Handle(ExportUserDataQuery request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new Exception("User not found");

        // RGPD: Export all user data in JSON format
        var userData = new
        {
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.DateOfBirth,
            user.IsEmailConfirmed,
            user.IsPhoneConfirmed,
            user.CreatedAt,
            user.LastLoginAt,
            Preferences = user.Preferences == null ? null : new
            {
                user.Preferences.PreferredTransportModes,
                user.Preferences.ExcludedTransportModes,
                user.Preferences.OptimizationCriteria,
                user.Preferences.MaxWalkingDistanceMeters,
                user.Preferences.WalkingSpeed,
                user.Preferences.AvoidTransfers,
                user.Preferences.MaxTransfers,
                user.Preferences.PreferDirectRoutes,
                user.Preferences.EnablePushNotifications,
                user.Preferences.EnableEmailNotifications,
                user.Preferences.EnableSmsNotifications,
                user.Preferences.NotifyDelays,
                user.Preferences.NotifyAlternativeRoutes,
                user.Preferences.PreferredLanguage,
                user.Preferences.PreferredCurrency
            },
            AccessibilityPreferences = user.AccessibilityPreferences == null ? null : new
            {
                user.AccessibilityPreferences.RequiresWheelchairAccess,
                user.AccessibilityPreferences.RequiresElevator,
                user.AccessibilityPreferences.RequiresAudioAnnouncements,
                user.AccessibilityPreferences.RequiresVisualAnnouncements,
                user.AccessibilityPreferences.RequiresLowFloorVehicles,
                user.AccessibilityPreferences.HasDifficultyWalking,
                user.AccessibilityPreferences.HasDifficultyClimbingStairs,
                user.AccessibilityPreferences.MaxStairsCount,
                user.AccessibilityPreferences.RequiresAssistance,
                user.AccessibilityPreferences.AssistanceType,
                user.AccessibilityPreferences.PrefersWideSeats,
                user.AccessibilityPreferences.RequiresServiceAnimal
            },
            FavoriteAddresses = user.FavoriteAddresses.Select(fa => new
            {
                fa.Id,
                fa.Label,
                fa.Address,
                fa.Latitude,
                fa.Longitude,
                fa.AdditionalInfo,
                fa.CreatedAt
            })
        };

        return JsonSerializer.Serialize(userData, new JsonSerializerOptions
        {
            WriteIndented = true
        });
    }
}
