using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Services;

/// <summary>
/// Interface pour les moteurs de calcul d'itinéraires (OTP, OSRM, etc.)
/// </summary>
public interface IRoutingEngine
{
    /// <summary>
    /// Nom du moteur (ex: "OpenTripPlanner", "OSRM")
    /// </summary>
    string EngineName { get; }

    /// <summary>
    /// Modes de transport supportés par ce moteur
    /// </summary>
    IEnumerable<TransportMode> SupportedModes { get; }

    /// <summary>
    /// Calcule des itinéraires pour un trajet donné
    /// </summary>
    /// <param name="journey">Demande de trajet</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    /// <returns>Liste d'itinéraires possibles</returns>
    Task<IEnumerable<Itinerary>> CalculateRoutesAsync(
        Journey journey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vérifie si le moteur peut traiter cette demande
    /// </summary>
    bool CanHandle(Journey journey);
}
