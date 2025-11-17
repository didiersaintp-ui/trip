using RealtimeService.Domain.Entities;
using RealtimeService.Domain.Repositories;
using RealtimeService.Infrastructure.Redis;

namespace RealtimeService.Infrastructure.Repositories;

/// <summary>
/// Implementation of IRealtimeRepository using Redis for primary storage
/// </summary>
public class RealtimeRepository : IRealtimeRepository
{
    private readonly RealtimeRedisService _redisService;

    public RealtimeRepository(RealtimeRedisService redisService)
    {
        _redisService = redisService;
    }

    #region TripUpdate Operations

    public async Task<TripUpdate?> GetTripUpdateAsync(string tripId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetTripUpdateAsync(tripId, cancellationToken);
    }

    public async Task<IEnumerable<TripUpdate>> GetTripUpdatesByRouteAsync(string routeId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetTripUpdatesByRouteAsync(routeId, cancellationToken);
    }

    public async Task<IEnumerable<TripUpdate>> GetActiveTripUpdatesAsync(CancellationToken cancellationToken = default)
    {
        return await _redisService.GetActiveTripUpdatesAsync(cancellationToken);
    }

    public async Task SaveTripUpdateAsync(TripUpdate tripUpdate, CancellationToken cancellationToken = default)
    {
        tripUpdate.UpdatedAt = DateTime.UtcNow;
        await _redisService.SaveTripUpdateAsync(tripUpdate, cancellationToken);
    }

    public async Task SaveTripUpdatesAsync(IEnumerable<TripUpdate> tripUpdates, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var tripUpdate in tripUpdates)
        {
            tripUpdate.UpdatedAt = now;
        }
        await _redisService.SaveTripUpdatesAsync(tripUpdates, cancellationToken);
    }

    public async Task DeleteExpiredTripUpdatesAsync(CancellationToken cancellationToken = default)
    {
        // Redis TTL handles expiration automatically
        // This method is a no-op for Redis-based implementation
        await Task.CompletedTask;
    }

    #endregion

    #region VehiclePosition Operations

    public async Task<VehiclePosition?> GetVehiclePositionAsync(string vehicleId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetVehiclePositionAsync(vehicleId, cancellationToken);
    }

    public async Task<IEnumerable<VehiclePosition>> GetVehiclePositionsByRouteAsync(string routeId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetVehiclePositionsByRouteAsync(routeId, cancellationToken);
    }

    public async Task<IEnumerable<VehiclePosition>> GetActiveVehiclePositionsAsync(CancellationToken cancellationToken = default)
    {
        return await _redisService.GetActiveVehiclePositionsAsync(cancellationToken);
    }

    public async Task<IEnumerable<VehiclePosition>> GetVehiclePositionsInBoundsAsync(
        double minLat, double minLon, double maxLat, double maxLon,
        CancellationToken cancellationToken = default)
    {
        // Get all vehicle positions and filter in-memory
        // For production, consider using Redis Geo commands
        var allPositions = await _redisService.GetActiveVehiclePositionsAsync(cancellationToken);

        return allPositions.Where(v =>
            v.Position.Latitude >= minLat &&
            v.Position.Latitude <= maxLat &&
            v.Position.Longitude >= minLon &&
            v.Position.Longitude <= maxLon);
    }

    public async Task SaveVehiclePositionAsync(VehiclePosition vehiclePosition, CancellationToken cancellationToken = default)
    {
        vehiclePosition.UpdatedAt = DateTime.UtcNow;
        await _redisService.SaveVehiclePositionAsync(vehiclePosition, cancellationToken);
    }

    public async Task SaveVehiclePositionsAsync(IEnumerable<VehiclePosition> vehiclePositions, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var vehiclePosition in vehiclePositions)
        {
            vehiclePosition.UpdatedAt = now;
        }
        await _redisService.SaveVehiclePositionsAsync(vehiclePositions, cancellationToken);
    }

    public async Task DeleteExpiredVehiclePositionsAsync(CancellationToken cancellationToken = default)
    {
        // Redis TTL handles expiration automatically
        await Task.CompletedTask;
    }

    #endregion

    #region Alert Operations

    public async Task<Alert?> GetAlertAsync(string alertId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetAlertAsync(alertId, cancellationToken);
    }

    public async Task<IEnumerable<Alert>> GetActiveAlertsAsync(CancellationToken cancellationToken = default)
    {
        return await _redisService.GetActiveAlertsAsync(cancellationToken);
    }

    public async Task<IEnumerable<Alert>> GetAlertsByRouteAsync(string routeId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetAlertsByRouteAsync(routeId, cancellationToken);
    }

    public async Task<IEnumerable<Alert>> GetAlertsByStopAsync(string stopId, CancellationToken cancellationToken = default)
    {
        return await _redisService.GetAlertsByStopAsync(stopId, cancellationToken);
    }

    public async Task SaveAlertAsync(Alert alert, CancellationToken cancellationToken = default)
    {
        alert.UpdatedAt = DateTime.UtcNow;
        await _redisService.SaveAlertAsync(alert, cancellationToken);
    }

    public async Task SaveAlertsAsync(IEnumerable<Alert> alerts, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var alert in alerts)
        {
            alert.UpdatedAt = now;
        }
        await _redisService.SaveAlertsAsync(alerts, cancellationToken);
    }

    public async Task DeleteExpiredAlertsAsync(CancellationToken cancellationToken = default)
    {
        // Redis TTL handles expiration automatically
        await Task.CompletedTask;
    }

    #endregion
}
