using GeocodingService.Domain.Entities;
using GeocodingService.Domain.ValueObjects;

namespace GeocodingService.Domain.Services;

/// <summary>
/// Interface pour les services de géocodage
/// </summary>
public interface IGeocodingService
{
    /// <summary>
    /// Recherche une adresse et retourne les résultats géocodés
    /// </summary>
    Task<IEnumerable<Address>> SearchAddressAsync(
        string query,
        int limit = 10,
        BoundingBox? boundingBox = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Géocodage inverse : trouve l'adresse à partir de coordonnées
    /// </summary>
    Task<Address?> ReverseGeocodeAsync(
        Coordinates coordinates,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Autocomplétion d'adresse pour la saisie utilisateur
    /// </summary>
    Task<IEnumerable<Address>> AutocompleteAsync(
        string query,
        int limit = 5,
        Coordinates? proximity = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Recherche de lieux d'intérêt (POI)
    /// </summary>
    Task<IEnumerable<Place>> SearchPlacesAsync(
        string query,
        string? category = null,
        BoundingBox? boundingBox = null,
        int limit = 10,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Recherche de lieux à proximité d'un point
    /// </summary>
    Task<IEnumerable<Place>> SearchNearbyPlacesAsync(
        Coordinates coordinates,
        double radiusMeters,
        string? category = null,
        int limit = 10,
        CancellationToken cancellationToken = default);
}
