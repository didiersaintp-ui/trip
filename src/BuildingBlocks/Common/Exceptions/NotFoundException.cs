namespace BuildingBlocks.Common.Exceptions;

/// <summary>
/// Exception thrown when a requested entity is not found
/// </summary>
public class NotFoundException : DomainException
{
    public string EntityName { get; }
    public object EntityId { get; }

    public NotFoundException(string entityName, object entityId)
        : base($"{entityName} with identifier '{entityId}' was not found.", "NOT_FOUND")
    {
        EntityName = entityName;
        EntityId = entityId;
    }

    public NotFoundException(string entityName, object entityId, string message)
        : base(message, "NOT_FOUND")
    {
        EntityName = entityName;
        EntityId = entityId;
    }

    public static NotFoundException For<TEntity>(object id)
    {
        return new NotFoundException(typeof(TEntity).Name, id);
    }
}
