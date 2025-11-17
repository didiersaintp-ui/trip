using RealtimeService.Domain.Entities;

namespace RealtimeService.Domain.Repositories;

/// <summary>
/// Repository interface for real-time data operations
/// </summary>
public interface IRealtimeRepository
{
    // TripUpdate operations
    Task<TripUpdate?> GetTripUpdateAsync(string tripId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TripUpdate>> GetTripUpdatesByRouteAsync(string routeId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TripUpdate>> GetActiveTripUpdatesAsync(CancellationToken cancellationToken = default);
    Task SaveTripUpdateAsync(TripUpdate tripUpdate, CancellationToken cancellationToken = default);
    Task SaveTripUpdatesAsync(IEnumerable<TripUpdate> tripUpdates, CancellationToken cancellationToken = default);
    Task DeleteExpiredTripUpdatesAsync(CancellationToken cancellationToken = default);

    // VehiclePosition operations
    Task<VehiclePosition?> GetVehiclePositionAsync(string vehicleId, CancellationToken cancellationToken = default);
    Task<IEnumerable<VehiclePosition>> GetVehiclePositionsByRouteAsync(string routeId, CancellationToken cancellationToken = default);
    Task<IEnumerable<VehiclePosition>> GetActiveVehiclePositionsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<VehiclePosition>> GetVehiclePositionsInBoundsAsync(
        double minLat, double minLon, double maxLat, double maxLon,
        CancellationToken cancellationToken = default);
    Task SaveVehiclePositionAsync(VehiclePosition vehiclePosition, CancellationToken cancellationToken = default);
    Task SaveVehiclePositionsAsync(IEnumerable<VehiclePosition> vehiclePositions, CancellationToken cancellationToken = default);
    Task DeleteExpiredVehiclePositionsAsync(CancellationToken cancellationToken = default);

    // Alert operations
    Task<Alert?> GetAlertAsync(string alertId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Alert>> GetActiveAlertsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Alert>> GetAlertsByRouteAsync(string routeId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Alert>> GetAlertsByStopAsync(string stopId, CancellationToken cancellationToken = default);
    Task SaveAlertAsync(Alert alert, CancellationToken cancellationToken = default);
    Task SaveAlertsAsync(IEnumerable<Alert> alerts, CancellationToken cancellationToken = default);
    Task DeleteExpiredAlertsAsync(CancellationToken cancellationToken = default);
}
