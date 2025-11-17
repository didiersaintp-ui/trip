namespace BuildingBlocks.Common.Exceptions;

/// <summary>
/// Exception thrown when there is a conflict with the current state
/// </summary>
public class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(message, "CONFLICT")
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException, "CONFLICT")
    {
    }

    public static ConflictException AlreadyExists(string entityName, object identifier)
    {
        return new ConflictException($"{entityName} with identifier '{identifier}' already exists.");
    }
}
