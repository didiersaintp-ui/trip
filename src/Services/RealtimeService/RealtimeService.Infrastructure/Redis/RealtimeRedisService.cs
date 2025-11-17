using StackExchange.Redis;
using System.Text.Json;
using RealtimeService.Domain.Entities;

namespace RealtimeService.Infrastructure.Redis;

/// <summary>
/// Redis service for ultra-fast real-time data storage and retrieval
/// </summary>
public class RealtimeRedisService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly JsonSerializerOptions _jsonOptions;

    // Redis key prefixes
    private const string TripUpdatePrefix = "rt:trip:";
    private const string VehiclePositionPrefix = "rt:vehicle:";
    private const string AlertPrefix = "rt:alert:";
    private const string RouteTripsPrefix = "rt:route_trips:";
    private const string RouteVehiclesPrefix = "rt:route_vehicles:";
    private const string RouteAlertsPrefix = "rt:route_alerts:";
    private const string StopAlertsPrefix = "rt:stop_alerts:";
    private const string AllTripsSet = "rt:all_trips";
    private const string AllVehiclesSet = "rt:all_vehicles";
    private const string AllAlertsSet = "rt:all_alerts";

    public RealtimeRedisService(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };
    }

    #region TripUpdate Operations

    public async Task SaveTripUpdateAsync(TripUpdate tripUpdate, CancellationToken cancellationToken = default)
    {
        var key = $"{TripUpdatePrefix}{tripUpdate.TripId}";
        var json = JsonSerializer.Serialize(tripUpdate, _jsonOptions);

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.StringSetAsync(key, json, TimeSpan.FromSeconds(tripUpdate.TtlSeconds ?? 90)),
            batch.SetAddAsync(AllTripsSet, tripUpdate.TripId),
            batch.SetAddAsync($"{RouteTripsPrefix}{tripUpdate.RouteId}", tripUpdate.TripId)
        };

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task SaveTripUpdatesAsync(IEnumerable<TripUpdate> tripUpdates, CancellationToken cancellationToken = default)
    {
        var batch = _db.CreateBatch();
        var tasks = new List<Task>();

        foreach (var tripUpdate in tripUpdates)
        {
            var key = $"{TripUpdatePrefix}{tripUpdate.TripId}";
            var json = JsonSerializer.Serialize(tripUpdate, _jsonOptions);

            tasks.Add(batch.StringSetAsync(key, json, TimeSpan.FromSeconds(tripUpdate.TtlSeconds ?? 90)));
            tasks.Add(batch.SetAddAsync(AllTripsSet, tripUpdate.TripId));
            tasks.Add(batch.SetAddAsync($"{RouteTripsPrefix}{tripUpdate.RouteId}", tripUpdate.TripId));
        }

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task<TripUpdate?> GetTripUpdateAsync(string tripId, CancellationToken cancellationToken = default)
    {
        var key = $"{TripUpdatePrefix}{tripId}";
        var json = await _db.StringGetAsync(key);

        return json.HasValue
            ? JsonSerializer.Deserialize<TripUpdate>(json.ToString(), _jsonOptions)
            : null;
    }

    public async Task<IEnumerable<TripUpdate>> GetTripUpdatesByRouteAsync(string routeId, CancellationToken cancellationToken = default)
    {
        var tripIds = await _db.SetMembersAsync($"{RouteTripsPrefix}{routeId}");
        var tasks = tripIds.Select(tripId => GetTripUpdateAsync(tripId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<TripUpdate>();
    }

    public async Task<IEnumerable<TripUpdate>> GetActiveTripUpdatesAsync(CancellationToken cancellationToken = default)
    {
        var tripIds = await _db.SetMembersAsync(AllTripsSet);
        var tasks = tripIds.Select(tripId => GetTripUpdateAsync(tripId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<TripUpdate>();
    }

    #endregion

    #region VehiclePosition Operations

    public async Task SaveVehiclePositionAsync(VehiclePosition vehiclePosition, CancellationToken cancellationToken = default)
    {
        var key = $"{VehiclePositionPrefix}{vehiclePosition.VehicleId}";
        var json = JsonSerializer.Serialize(vehiclePosition, _jsonOptions);

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.StringSetAsync(key, json, TimeSpan.FromSeconds(vehiclePosition.TtlSeconds ?? 30)),
            batch.SetAddAsync(AllVehiclesSet, vehiclePosition.VehicleId)
        };

        if (!string.IsNullOrEmpty(vehiclePosition.RouteId))
        {
            tasks.Add(batch.SetAddAsync($"{RouteVehiclesPrefix}{vehiclePosition.RouteId}", vehiclePosition.VehicleId));
        }

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task SaveVehiclePositionsAsync(IEnumerable<VehiclePosition> vehiclePositions, CancellationToken cancellationToken = default)
    {
        var batch = _db.CreateBatch();
        var tasks = new List<Task>();

        foreach (var vehiclePosition in vehiclePositions)
        {
            var key = $"{VehiclePositionPrefix}{vehiclePosition.VehicleId}";
            var json = JsonSerializer.Serialize(vehiclePosition, _jsonOptions);

            tasks.Add(batch.StringSetAsync(key, json, TimeSpan.FromSeconds(vehiclePosition.TtlSeconds ?? 30)));
            tasks.Add(batch.SetAddAsync(AllVehiclesSet, vehiclePosition.VehicleId));

            if (!string.IsNullOrEmpty(vehiclePosition.RouteId))
            {
                tasks.Add(batch.SetAddAsync($"{RouteVehiclesPrefix}{vehiclePosition.RouteId}", vehiclePosition.VehicleId));
            }
        }

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task<VehiclePosition?> GetVehiclePositionAsync(string vehicleId, CancellationToken cancellationToken = default)
    {
        var key = $"{VehiclePositionPrefix}{vehicleId}";
        var json = await _db.StringGetAsync(key);

        return json.HasValue
            ? JsonSerializer.Deserialize<VehiclePosition>(json.ToString(), _jsonOptions)
            : null;
    }

    public async Task<IEnumerable<VehiclePosition>> GetVehiclePositionsByRouteAsync(string routeId, CancellationToken cancellationToken = default)
    {
        var vehicleIds = await _db.SetMembersAsync($"{RouteVehiclesPrefix}{routeId}");
        var tasks = vehicleIds.Select(vehicleId => GetVehiclePositionAsync(vehicleId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<VehiclePosition>();
    }

    public async Task<IEnumerable<VehiclePosition>> GetActiveVehiclePositionsAsync(CancellationToken cancellationToken = default)
    {
        var vehicleIds = await _db.SetMembersAsync(AllVehiclesSet);
        var tasks = vehicleIds.Select(vehicleId => GetVehiclePositionAsync(vehicleId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<VehiclePosition>();
    }

    #endregion

    #region Alert Operations

    public async Task SaveAlertAsync(Alert alert, CancellationToken cancellationToken = default)
    {
        var key = $"{AlertPrefix}{alert.Id}";
        var json = JsonSerializer.Serialize(alert, _jsonOptions);

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.StringSetAsync(key, json, TimeSpan.FromSeconds(alert.TtlSeconds ?? 300)),
            batch.SetAddAsync(AllAlertsSet, alert.Id)
        };

        foreach (var entity in alert.InformedEntities)
        {
            if (!string.IsNullOrEmpty(entity.RouteId))
            {
                tasks.Add(batch.SetAddAsync($"{RouteAlertsPrefix}{entity.RouteId}", alert.Id));
            }
            if (!string.IsNullOrEmpty(entity.StopId))
            {
                tasks.Add(batch.SetAddAsync($"{StopAlertsPrefix}{entity.StopId}", alert.Id));
            }
        }

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task SaveAlertsAsync(IEnumerable<Alert> alerts, CancellationToken cancellationToken = default)
    {
        var batch = _db.CreateBatch();
        var tasks = new List<Task>();

        foreach (var alert in alerts)
        {
            var key = $"{AlertPrefix}{alert.Id}";
            var json = JsonSerializer.Serialize(alert, _jsonOptions);

            tasks.Add(batch.StringSetAsync(key, json, TimeSpan.FromSeconds(alert.TtlSeconds ?? 300)));
            tasks.Add(batch.SetAddAsync(AllAlertsSet, alert.Id));

            foreach (var entity in alert.InformedEntities)
            {
                if (!string.IsNullOrEmpty(entity.RouteId))
                {
                    tasks.Add(batch.SetAddAsync($"{RouteAlertsPrefix}{entity.RouteId}", alert.Id));
                }
                if (!string.IsNullOrEmpty(entity.StopId))
                {
                    tasks.Add(batch.SetAddAsync($"{StopAlertsPrefix}{entity.StopId}", alert.Id));
                }
            }
        }

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task<Alert?> GetAlertAsync(string alertId, CancellationToken cancellationToken = default)
    {
        var key = $"{AlertPrefix}{alertId}";
        var json = await _db.StringGetAsync(key);

        return json.HasValue
            ? JsonSerializer.Deserialize<Alert>(json.ToString(), _jsonOptions)
            : null;
    }

    public async Task<IEnumerable<Alert>> GetActiveAlertsAsync(CancellationToken cancellationToken = default)
    {
        var alertIds = await _db.SetMembersAsync(AllAlertsSet);
        var tasks = alertIds.Select(alertId => GetAlertAsync(alertId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<Alert>();
    }

    public async Task<IEnumerable<Alert>> GetAlertsByRouteAsync(string routeId, CancellationToken cancellationToken = default)
    {
        var alertIds = await _db.SetMembersAsync($"{RouteAlertsPrefix}{routeId}");
        var tasks = alertIds.Select(alertId => GetAlertAsync(alertId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<Alert>();
    }

    public async Task<IEnumerable<Alert>> GetAlertsByStopAsync(string stopId, CancellationToken cancellationToken = default)
    {
        var alertIds = await _db.SetMembersAsync($"{StopAlertsPrefix}{stopId}");
        var tasks = alertIds.Select(alertId => GetAlertAsync(alertId.ToString(), cancellationToken));
        var results = await Task.WhenAll(tasks);

        return results.Where(r => r != null).Cast<Alert>();
    }

    #endregion

    #region Health Check

    public async Task<bool> IsHealthyAsync()
    {
        try
        {
            await _db.PingAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    #endregion
}
