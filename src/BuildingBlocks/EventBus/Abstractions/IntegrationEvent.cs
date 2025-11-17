namespace BuildingBlocks.EventBus.Abstractions;

/// <summary>
/// Base class for integration events
/// Integration events are used to communicate between different bounded contexts or microservices
/// </summary>
public abstract record IntegrationEvent
{
    /// <summary>
    /// Unique identifier for the event
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Date and time when the event was created (UTC)
    /// </summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>
    /// Correlation ID for distributed tracing
    /// </summary>
    public string? CorrelationId { get; init; }

    /// <summary>
    /// User who triggered the event
    /// </summary>
    public string? UserId { get; init; }

    /// <summary>
    /// Additional metadata
    /// </summary>
    public Dictionary<string, object>? Metadata { get; init; }

    protected IntegrationEvent()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }

    protected IntegrationEvent(Guid id, DateTime createdAt)
    {
        Id = id;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// Create a copy with correlation ID
    /// </summary>
    public IntegrationEvent WithCorrelationId(string correlationId)
    {
        return this with { CorrelationId = correlationId };
    }

    /// <summary>
    /// Create a copy with user ID
    /// </summary>
    public IntegrationEvent WithUserId(string userId)
    {
        return this with { UserId = userId };
    }

    /// <summary>
    /// Create a copy with metadata
    /// </summary>
    public IntegrationEvent WithMetadata(Dictionary<string, object> metadata)
    {
        return this with { Metadata = metadata };
    }
}
