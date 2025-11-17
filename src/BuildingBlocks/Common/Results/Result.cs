namespace BuildingBlocks.Common.Results;

/// <summary>
/// Represents the result of an operation without a return value
/// </summary>
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }
    public List<Error> Errors { get; }

    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess && error != null)
        {
            throw new InvalidOperationException("A successful result cannot have an error.");
        }

        if (!isSuccess && error == null)
        {
            throw new InvalidOperationException("A failed result must have an error.");
        }

        IsSuccess = isSuccess;
        Error = error;
        Errors = new List<Error>();

        if (error != null)
        {
            Errors.Add(error);
        }
    }

    protected Result(bool isSuccess, List<Error> errors)
    {
        if (isSuccess && errors.Any())
        {
            throw new InvalidOperationException("A successful result cannot have errors.");
        }

        if (!isSuccess && !errors.Any())
        {
            throw new InvalidOperationException("A failed result must have at least one error.");
        }

        IsSuccess = isSuccess;
        Errors = errors;
        Error = errors.FirstOrDefault();
    }

    /// <summary>
    /// Create a successful result
    /// </summary>
    public static Result Success()
    {
        return new Result(true, error: null);
    }

    /// <summary>
    /// Create a failed result with an error
    /// </summary>
    public static Result Failure(Error error)
    {
        return new Result(false, error);
    }

    /// <summary>
    /// Create a failed result with a code and message
    /// </summary>
    public static Result Failure(string code, string message)
    {
        return new Result(false, new Error(code, message));
    }

    /// <summary>
    /// Create a failed result with multiple errors
    /// </summary>
    public static Result Failure(List<Error> errors)
    {
        return new Result(false, errors);
    }

    /// <summary>
    /// Create a failed result with multiple errors
    /// </summary>
    public static Result Failure(params Error[] errors)
    {
        return new Result(false, errors.ToList());
    }

    /// <summary>
    /// Combine multiple results into one
    /// </summary>
    public static Result Combine(params Result[] results)
    {
        var failures = results.Where(r => r.IsFailure).ToList();

        if (!failures.Any())
        {
            return Success();
        }

        var errors = failures.SelectMany(f => f.Errors).ToList();
        return Failure(errors);
    }

    /// <summary>
    /// Execute an action if the result is successful
    /// </summary>
    public Result OnSuccess(Action action)
    {
        if (IsSuccess)
        {
            action();
        }

        return this;
    }

    /// <summary>
    /// Execute an action if the result is a failure
    /// </summary>
    public Result OnFailure(Action<Error?> action)
    {
        if (IsFailure)
        {
            action(Error);
        }

        return this;
    }

    /// <summary>
    /// Match the result to execute different actions based on success or failure
    /// </summary>
    public T Match<T>(Func<T> onSuccess, Func<Error?, T> onFailure)
    {
        return IsSuccess ? onSuccess() : onFailure(Error);
    }

    public override string ToString()
    {
        return IsSuccess
            ? "Success"
            : $"Failure: {string.Join(", ", Errors.Select(e => e.Message))}";
    }
}

/// <summary>
/// Represents an error in a Result
/// </summary>
public record Error
{
    public string Code { get; init; }
    public string Message { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }

    public Error(string code, string message, Dictionary<string, object>? metadata = null)
    {
        Code = code;
        Message = message;
        Metadata = metadata;
    }

    public static Error None => new(string.Empty, string.Empty);
    public static Error NullValue(string name) => new("NULL_VALUE", $"{name} is null.");
    public static Error NotFound(string name) => new("NOT_FOUND", $"{name} was not found.");
    public static Error Validation(string message) => new("VALIDATION_ERROR", message);
    public static Error Conflict(string message) => new("CONFLICT", message);
    public static Error Unauthorized(string message = "Unauthorized access.") => new("UNAUTHORIZED", message);
    public static Error Forbidden(string message = "Forbidden access.") => new("FORBIDDEN", message);

    public Error WithMetadata(string key, object value)
    {
        var metadata = Metadata ?? new Dictionary<string, object>();
        metadata[key] = value;
        return this with { Metadata = metadata };
    }

    public override string ToString()
    {
        return $"[{Code}] {Message}";
    }
}
