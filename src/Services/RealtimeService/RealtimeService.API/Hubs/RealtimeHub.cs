using Microsoft.AspNetCore.SignalR;
using RealtimeService.Domain.Repositories;

namespace RealtimeService.API.Hubs;

/// <summary>
/// SignalR hub for real-time streaming of transit data
/// Clients can subscribe to updates for specific routes, vehicles, or geographic areas
/// </summary>
public class RealtimeHub : Hub
{
    private readonly IRealtimeRepository _repository;
    private readonly ILogger<RealtimeHub> _logger;

    public RealtimeHub(IRealtimeRepository repository, ILogger<RealtimeHub> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Subscribe to updates for a specific route
    /// </summary>
    public async Task SubscribeToRoute(string routeId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"route_{routeId}");
        _logger.LogInformation(
            "Client {ConnectionId} subscribed to route {RouteId}",
            Context.ConnectionId, routeId);

        // Send initial data
        var tripUpdates = await _repository.GetTripUpdatesByRouteAsync(routeId);
        var vehiclePositions = await _repository.GetVehiclePositionsByRouteAsync(routeId);
        var alerts = await _repository.GetAlertsByRouteAsync(routeId);

        await Clients.Caller.SendAsync("InitialData", new
        {
            TripUpdates = tripUpdates,
            VehiclePositions = vehiclePositions,
            Alerts = alerts
        });
    }

    /// <summary>
    /// Unsubscribe from updates for a specific route
    /// </summary>
    public async Task UnsubscribeFromRoute(string routeId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"route_{routeId}");
        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from route {RouteId}",
            Context.ConnectionId, routeId);
    }

    /// <summary>
    /// Subscribe to updates for a specific vehicle
    /// </summary>
    public async Task SubscribeToVehicle(string vehicleId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"vehicle_{vehicleId}");
        _logger.LogInformation(
            "Client {ConnectionId} subscribed to vehicle {VehicleId}",
            Context.ConnectionId, vehicleId);

        // Send initial data
        var vehiclePosition = await _repository.GetVehiclePositionAsync(vehicleId);
        if (vehiclePosition != null)
        {
            await Clients.Caller.SendAsync("VehiclePositionUpdate", vehiclePosition);
        }
    }

    /// <summary>
    /// Unsubscribe from updates for a specific vehicle
    /// </summary>
    public async Task UnsubscribeFromVehicle(string vehicleId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"vehicle_{vehicleId}");
        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from vehicle {VehicleId}",
            Context.ConnectionId, vehicleId);
    }

    /// <summary>
    /// Subscribe to all real-time updates (use with caution - high volume)
    /// </summary>
    public async Task SubscribeToAll()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "all");
        _logger.LogInformation(
            "Client {ConnectionId} subscribed to all updates",
            Context.ConnectionId);
    }

    /// <summary>
    /// Unsubscribe from all updates
    /// </summary>
    public async Task UnsubscribeFromAll()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "all");
        _logger.LogInformation(
            "Client {ConnectionId} unsubscribed from all updates",
            Context.ConnectionId);
    }

    /// <summary>
    /// Subscribe to updates for a geographic bounding box
    /// </summary>
    public async Task SubscribeToArea(double minLat, double minLon, double maxLat, double maxLon)
    {
        var areaKey = $"area_{minLat}_{minLon}_{maxLat}_{maxLon}";
        await Groups.AddToGroupAsync(Context.ConnectionId, areaKey);
        _logger.LogInformation(
            "Client {ConnectionId} subscribed to area [{MinLat},{MinLon}] to [{MaxLat},{MaxLon}]",
            Context.ConnectionId, minLat, minLon, maxLat, maxLon);

        // Send initial data for the area
        var vehiclePositions = await _repository.GetVehiclePositionsInBoundsAsync(
            minLat, minLon, maxLat, maxLon);

        await Clients.Caller.SendAsync("VehiclePositionsInArea", vehiclePositions);
    }
}
