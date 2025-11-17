namespace BuildingBlocks.EventBus.Abstractions;

/// <summary>
/// Interface for handling integration events
/// </summary>
public interface IIntegrationEventHandler<in TIntegrationEvent>
    where TIntegrationEvent : IntegrationEvent
{
    /// <summary>
    /// Handle the integration event
    /// </summary>
    Task HandleAsync(TIntegrationEvent @event, CancellationToken cancellationToken = default);
}

/// <summary>
/// Non-generic marker interface for integration event handlers
/// </summary>
public interface IIntegrationEventHandler
{
    /// <summary>
    /// Handle the integration event dynamically
    /// </summary>
    Task HandleAsync(IntegrationEvent @event, CancellationToken cancellationToken = default);
}
