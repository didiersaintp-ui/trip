using AutoMapper;
using MediatR;
using RoutingService.Application.Commands;
using RoutingService.Application.DTOs;
using RoutingService.Domain.Services;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Application.Handlers;

public class PlanJourneyCommandHandler : IRequestHandler<PlanJourneyCommand, PlanJourneyResponse>
{
    private readonly IRoutingOrchestrator _routingOrchestrator;
    private readonly IMapper _mapper;

    public PlanJourneyCommandHandler(
        IRoutingOrchestrator routingOrchestrator,
        IMapper mapper)
    {
        _routingOrchestrator = routingOrchestrator;
        _mapper = mapper;
    }

    public async Task<PlanJourneyResponse> Handle(
        PlanJourneyCommand request,
        CancellationToken cancellationToken)
    {
        // Mapper la commande vers un Journey
        var journey = MapToJourney(request);

        // Calculer les itinéraires via l'orchestrateur
        var itineraries = await _routingOrchestrator.PlanJourneyAsync(journey, cancellationToken);

        // Mapper les itinéraires vers DTOs
        var itineraryDtos = itineraries
            .Select(i => _mapper.Map<ItineraryDto>(i))
            .ToList();

        return new PlanJourneyResponse
        {
            Itineraries = itineraryDtos,
            TotalResults = itineraryDtos.Count,
            SearchTime = DateTime.UtcNow
        };
    }

    private Journey MapToJourney(PlanJourneyCommand command)
    {
        var profile = Enum.Parse<OptimizationProfile>(command.Profile);

        var allowedModes = command.AllowedModes?.Any() == true
            ? command.AllowedModes.Select(m => Enum.Parse<TransportMode>(m)).ToList()
            : GetDefaultModes();

        var preferences = new JourneyPreferences
        {
            CustomWeights = command.Preferences?.CustomWeights != null
                ? _mapper.Map<OptimizationWeights>(command.Preferences.CustomWeights)
                : null,
            MaxTransfers = command.Preferences?.MaxTransfers,
            MaxWalkDistance = command.Preferences?.MaxWalkDistance,
            WalkSpeed = command.Preferences?.WalkSpeed ?? 5.0,
            BikeSpeed = command.Preferences?.BikeSpeed ?? 15.0,
            AccessibleOnly = command.Preferences?.AccessibleOnly ?? false,
            AvoidStairs = command.Preferences?.AvoidStairs ?? false
        };

        return new Journey
        {
            Origin = _mapper.Map<Location>(command.Origin),
            Destination = _mapper.Map<Location>(command.Destination),
            DepartureTime = command.DepartureTime ?? DateTime.UtcNow,
            ArrivalTime = command.ArrivalTime,
            AllowedModes = allowedModes,
            Profile = profile,
            Preferences = preferences
        };
    }

    private static List<TransportMode> GetDefaultModes()
    {
        return new List<TransportMode>
        {
            TransportMode.Walk,
            TransportMode.Bus,
            TransportMode.Metro,
            TransportMode.Tram,
            TransportMode.Train
        };
    }
}

/// <summary>
/// Interface pour l'orchestrateur de routing (sera implémentée dans Infrastructure)
/// </summary>
public interface IRoutingOrchestrator
{
    Task<IEnumerable<RoutingService.Domain.Entities.Itinerary>> PlanJourneyAsync(
        Journey journey,
        CancellationToken cancellationToken = default);
}
