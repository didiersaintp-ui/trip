namespace BuildingBlocks.Common.Exceptions;

/// <summary>
/// Base exception for domain-specific errors
/// </summary>
public class DomainException : Exception
{
    public string Code { get; }
    public Dictionary<string, object> Metadata { get; }

    public DomainException(string message, string? code = null)
        : base(message)
    {
        Code = code ?? "DOMAIN_ERROR";
        Metadata = new Dictionary<string, object>();
    }

    public DomainException(string message, Exception innerException, string? code = null)
        : base(message, innerException)
    {
        Code = code ?? "DOMAIN_ERROR";
        Metadata = new Dictionary<string, object>();
    }

    public DomainException WithMetadata(string key, object value)
    {
        Metadata[key] = value;
        return this;
    }
}
