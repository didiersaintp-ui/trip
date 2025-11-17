using System;
using System.Collections.Generic;
using MediatR;
using UserService.Application.DTOs;

namespace UserService.Application.Commands;

public record UpdatePreferencesCommand(
    Guid UserId,
    List<string>? PreferredTransportModes = null,
    List<string>? ExcludedTransportModes = null,
    string? OptimizationCriteria = null,
    int? MaxWalkingDistanceMeters = null,
    string? WalkingSpeed = null,
    bool? AvoidTransfers = null,
    int? MaxTransfers = null,
    bool? PreferDirectRoutes = null,
    bool? EnablePushNotifications = null,
    bool? EnableEmailNotifications = null,
    bool? EnableSmsNotifications = null,
    bool? NotifyDelays = null,
    bool? NotifyAlternativeRoutes = null,
    string? PreferredLanguage = null,
    string? PreferredCurrency = null) : IRequest<UserPreferencesDto>;
