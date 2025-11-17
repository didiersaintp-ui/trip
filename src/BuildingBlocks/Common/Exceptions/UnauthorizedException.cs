namespace BuildingBlocks.Common.Exceptions;

/// <summary>
/// Exception thrown when an unauthorized access attempt is made
/// </summary>
public class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message)
        : base(message, "UNAUTHORIZED")
    {
    }

    public UnauthorizedException(string message, Exception innerException)
        : base(message, innerException, "UNAUTHORIZED")
    {
    }

    public static UnauthorizedException Default()
    {
        return new UnauthorizedException("You are not authorized to perform this action.");
    }
}
