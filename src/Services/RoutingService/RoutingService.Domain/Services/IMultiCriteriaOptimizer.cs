using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Services;

/// <summary>
/// Interface pour l'optimisation multi-critères des itinéraires
/// </summary>
public interface IMultiCriteriaOptimizer
{
    /// <summary>
    /// Calcule le score global d'un itinéraire selon les poids donnés
    /// Score = α*temps + β*coût + γ*carbone + δ*confort + ε*calories
    /// </summary>
    /// <param name="itinerary">Itinéraire à évaluer</param>
    /// <param name="weights">Poids des critères</param>
    /// <returns>Score entre 0 et 100 (plus élevé = meilleur)</returns>
    double CalculateScore(Itinerary itinerary, OptimizationWeights weights);

    /// <summary>
    /// Trie une liste d'itinéraires selon les critères d'optimisation
    /// </summary>
    /// <param name="itineraries">Itinéraires à trier</param>
    /// <param name="profile">Profil d'optimisation</param>
    /// <param name="customWeights">Poids personnalisés (optionnel)</param>
    /// <returns>Itinéraires triés du meilleur au moins bon</returns>
    IEnumerable<Itinerary> RankItineraries(
        IEnumerable<Itinerary> itineraries,
        OptimizationProfile profile,
        OptimizationWeights? customWeights = null);

    /// <summary>
    /// Calcule les scores détaillés par critère pour un itinéraire
    /// </summary>
    /// <param name="itinerary">Itinéraire à évaluer</param>
    /// <param name="allItineraries">Tous les itinéraires (pour normalisation)</param>
    /// <returns>Scores normalisés par critère</returns>
    CriteriaScores CalculateDetailedScores(
        Itinerary itinerary,
        IEnumerable<Itinerary> allItineraries);
}
