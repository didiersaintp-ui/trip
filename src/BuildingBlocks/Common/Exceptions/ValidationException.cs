namespace BuildingBlocks.Common.Exceptions;

/// <summary>
/// Exception thrown when validation fails
/// </summary>
public class ValidationException : DomainException
{
    public Dictionary<string, string[]> Errors { get; }

    public ValidationException(string message)
        : base(message, "VALIDATION_ERROR")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(string message, Dictionary<string, string[]> errors)
        : base(message, "VALIDATION_ERROR")
    {
        Errors = errors;
    }

    public ValidationException(Dictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", "VALIDATION_ERROR")
    {
        Errors = errors;
    }

    public ValidationException WithError(string propertyName, string errorMessage)
    {
        if (!Errors.ContainsKey(propertyName))
        {
            Errors[propertyName] = new[] { errorMessage };
        }
        else
        {
            var existingErrors = Errors[propertyName].ToList();
            existingErrors.Add(errorMessage);
            Errors[propertyName] = existingErrors.ToArray();
        }
        return this;
    }

    public ValidationException WithErrors(string propertyName, params string[] errorMessages)
    {
        Errors[propertyName] = errorMessages;
        return this;
    }
}
