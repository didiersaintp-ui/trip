namespace BuildingBlocks.EventBus.Abstractions;

/// <summary>
/// Interface for the event bus
/// </summary>
public interface IEventBus
{
    /// <summary>
    /// Publish an integration event
    /// </summary>
    Task PublishAsync<TIntegrationEvent>(
        TIntegrationEvent @event,
        CancellationToken cancellationToken = default)
        where TIntegrationEvent : IntegrationEvent;

    /// <summary>
    /// Subscribe to an integration event
    /// </summary>
    void Subscribe<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    /// <summary>
    /// Unsubscribe from an integration event
    /// </summary>
    void Unsubscribe<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    /// <summary>
    /// Start consuming messages
    /// </summary>
    void StartConsuming();

    /// <summary>
    /// Stop consuming messages
    /// </summary>
    void StopConsuming();
}
