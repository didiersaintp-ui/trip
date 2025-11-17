namespace BuildingBlocks.Common.Results;

/// <summary>
/// Represents the result of an operation with a return value
/// </summary>
public class Result<T> : Result
{
    private readonly T? _value;

    public T Value
    {
        get
        {
            if (IsFailure)
            {
                throw new InvalidOperationException("Cannot access value of a failed result.");
            }

            return _value!;
        }
    }

    protected internal Result(T? value, bool isSuccess, Error? error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    protected internal Result(T? value, bool isSuccess, List<Error> errors)
        : base(isSuccess, errors)
    {
        _value = value;
    }

    /// <summary>
    /// Create a successful result with a value
    /// </summary>
    public static Result<T> Success(T value)
    {
        return new Result<T>(value, true, error: null);
    }

    /// <summary>
    /// Create a failed result with an error
    /// </summary>
    public new static Result<T> Failure(Error error)
    {
        return new Result<T>(default, false, error);
    }

    /// <summary>
    /// Create a failed result with a code and message
    /// </summary>
    public new static Result<T> Failure(string code, string message)
    {
        return new Result<T>(default, false, new Error(code, message));
    }

    /// <summary>
    /// Create a failed result with multiple errors
    /// </summary>
    public new static Result<T> Failure(List<Error> errors)
    {
        return new Result<T>(default, false, errors);
    }

    /// <summary>
    /// Create a failed result with multiple errors
    /// </summary>
    public new static Result<T> Failure(params Error[] errors)
    {
        return new Result<T>(default, false, errors.ToList());
    }

    /// <summary>
    /// Implicit conversion from T to Result<T>
    /// </summary>
    public static implicit operator Result<T>(T value)
    {
        return Success(value);
    }

    /// <summary>
    /// Implicit conversion from Error to Result<T>
    /// </summary>
    public static implicit operator Result<T>(Error error)
    {
        return Failure(error);
    }

    /// <summary>
    /// Execute an action if the result is successful
    /// </summary>
    public Result<T> OnSuccess(Action<T> action)
    {
        if (IsSuccess)
        {
            action(Value);
        }

        return this;
    }

    /// <summary>
    /// Execute an action if the result is a failure
    /// </summary>
    public new Result<T> OnFailure(Action<Error?> action)
    {
        if (IsFailure)
        {
            action(Error);
        }

        return this;
    }

    /// <summary>
    /// Map the value to a different type if successful
    /// </summary>
    public Result<TOutput> Map<TOutput>(Func<T, TOutput> mapper)
    {
        return IsSuccess
            ? Result<TOutput>.Success(mapper(Value))
            : Result<TOutput>.Failure(Errors);
    }

    /// <summary>
    /// Bind the result to another operation
    /// </summary>
    public Result<TOutput> Bind<TOutput>(Func<T, Result<TOutput>> binder)
    {
        return IsSuccess
            ? binder(Value)
            : Result<TOutput>.Failure(Errors);
    }

    /// <summary>
    /// Async version of Map
    /// </summary>
    public async Task<Result<TOutput>> MapAsync<TOutput>(Func<T, Task<TOutput>> mapper)
    {
        return IsSuccess
            ? Result<TOutput>.Success(await mapper(Value))
            : Result<TOutput>.Failure(Errors);
    }

    /// <summary>
    /// Async version of Bind
    /// </summary>
    public async Task<Result<TOutput>> BindAsync<TOutput>(Func<T, Task<Result<TOutput>>> binder)
    {
        return IsSuccess
            ? await binder(Value)
            : Result<TOutput>.Failure(Errors);
    }

    /// <summary>
    /// Match the result to execute different functions based on success or failure
    /// </summary>
    public TOutput Match<TOutput>(Func<T, TOutput> onSuccess, Func<Error?, TOutput> onFailure)
    {
        return IsSuccess ? onSuccess(Value) : onFailure(Error);
    }

    /// <summary>
    /// Get the value or a default value
    /// </summary>
    public T? GetValueOrDefault(T? defaultValue = default)
    {
        return IsSuccess ? Value : defaultValue;
    }

    /// <summary>
    /// Get the value or throw an exception
    /// </summary>
    public T GetValueOrThrow()
    {
        if (IsFailure)
        {
            throw new InvalidOperationException(Error?.Message ?? "Operation failed.");
        }

        return Value;
    }

    /// <summary>
    /// Try to get the value
    /// </summary>
    public bool TryGetValue(out T? value)
    {
        if (IsSuccess)
        {
            value = Value;
            return true;
        }

        value = default;
        return false;
    }

    public override string ToString()
    {
        return IsSuccess
            ? $"Success: {Value}"
            : $"Failure: {string.Join(", ", Errors.Select(e => e.Message))}";
    }
}

/// <summary>
/// Extension methods for Result
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Execute an async action if the result is successful
    /// </summary>
    public static async Task<Result<T>> OnSuccessAsync<T>(
        this Result<T> result,
        Func<T, Task> action)
    {
        if (result.IsSuccess)
        {
            await action(result.Value);
        }

        return result;
    }

    /// <summary>
    /// Execute an async action if the result is a failure
    /// </summary>
    public static async Task<Result<T>> OnFailureAsync<T>(
        this Result<T> result,
        Func<Error?, Task> action)
    {
        if (result.IsFailure)
        {
            await action(result.Error);
        }

        return result;
    }

    /// <summary>
    /// Ensure a condition is met, otherwise return a failure
    /// </summary>
    public static Result<T> Ensure<T>(
        this Result<T> result,
        Func<T, bool> predicate,
        Error error)
    {
        if (result.IsFailure)
        {
            return result;
        }

        return predicate(result.Value)
            ? result
            : Result<T>.Failure(error);
    }

    /// <summary>
    /// Tap into the result to perform side effects
    /// </summary>
    public static Result<T> Tap<T>(this Result<T> result, Action<T> action)
    {
        if (result.IsSuccess)
        {
            action(result.Value);
        }

        return result;
    }

    /// <summary>
    /// Async version of Tap
    /// </summary>
    public static async Task<Result<T>> TapAsync<T>(
        this Result<T> result,
        Func<T, Task> action)
    {
        if (result.IsSuccess)
        {
            await action(result.Value);
        }

        return result;
    }
}
