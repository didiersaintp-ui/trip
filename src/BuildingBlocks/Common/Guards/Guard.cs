using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using BuildingBlocks.Common.Exceptions;

namespace BuildingBlocks.Common.Guards;

/// <summary>
/// Guard clauses for defensive programming and validation
/// </summary>
public static class Guard
{
    /// <summary>
    /// Guard against null values
    /// </summary>
    public static T AgainstNull<T>(
        [NotNull] T? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where T : class
    {
        if (value is null)
        {
            throw new ArgumentNullException(paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against null or empty strings
    /// </summary>
    public static string AgainstNullOrEmpty(
        [NotNull] string? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (string.IsNullOrEmpty(value))
        {
            throw new ArgumentException("Value cannot be null or empty.", paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against null or whitespace strings
    /// </summary>
    public static string AgainstNullOrWhiteSpace(
        [NotNull] string? value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against empty Guid
    /// </summary>
    public static Guid AgainstEmptyGuid(
        Guid value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Guid cannot be empty.", paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against negative numbers
    /// </summary>
    public static T AgainstNegative<T>(
        T value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (value.CompareTo(default(T)) < 0)
        {
            throw new ArgumentException("Value cannot be negative.", paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against negative or zero numbers
    /// </summary>
    public static T AgainstNegativeOrZero<T>(
        T value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (value.CompareTo(default(T)) <= 0)
        {
            throw new ArgumentException("Value cannot be negative or zero.", paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against values out of range
    /// </summary>
    public static T AgainstOutOfRange<T>(
        T value,
        T min,
        T max,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where T : struct, IComparable<T>
    {
        if (value.CompareTo(min) < 0 || value.CompareTo(max) > 0)
        {
            throw new ArgumentOutOfRangeException(paramName, $"Value must be between {min} and {max}.");
        }

        return value;
    }

    /// <summary>
    /// Guard against empty collections
    /// </summary>
    public static IEnumerable<T> AgainstNullOrEmpty<T>(
        [NotNull] IEnumerable<T>? collection,
        [CallerArgumentExpression(nameof(collection))] string? paramName = null)
    {
        if (collection is null || !collection.Any())
        {
            throw new ArgumentException("Collection cannot be null or empty.", paramName);
        }

        return collection;
    }

    /// <summary>
    /// Guard against invalid length
    /// </summary>
    public static string AgainstInvalidLength(
        string value,
        int minLength,
        int maxLength,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        AgainstNull(value, paramName);

        if (value.Length < minLength || value.Length > maxLength)
        {
            throw new ArgumentException(
                $"String length must be between {minLength} and {maxLength} characters.",
                paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against invalid email format
    /// </summary>
    public static string AgainstInvalidEmail(
        string email,
        [CallerArgumentExpression(nameof(email))] string? paramName = null)
    {
        AgainstNullOrWhiteSpace(email, paramName);

        var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        if (!System.Text.RegularExpressions.Regex.IsMatch(email, emailPattern))
        {
            throw new ArgumentException("Invalid email format.", paramName);
        }

        return email;
    }

    /// <summary>
    /// Guard against invalid format using regex pattern
    /// </summary>
    public static string AgainstInvalidFormat(
        string value,
        string pattern,
        string errorMessage,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        AgainstNullOrWhiteSpace(value, paramName);

        if (!System.Text.RegularExpressions.Regex.IsMatch(value, pattern))
        {
            throw new ArgumentException(errorMessage, paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard against past dates
    /// </summary>
    public static DateTime AgainstPastDate(
        DateTime date,
        [CallerArgumentExpression(nameof(date))] string? paramName = null)
    {
        if (date < DateTime.UtcNow)
        {
            throw new ArgumentException("Date cannot be in the past.", paramName);
        }

        return date;
    }

    /// <summary>
    /// Guard against future dates
    /// </summary>
    public static DateTime AgainstFutureDate(
        DateTime date,
        [CallerArgumentExpression(nameof(date))] string? paramName = null)
    {
        if (date > DateTime.UtcNow)
        {
            throw new ArgumentException("Date cannot be in the future.", paramName);
        }

        return date;
    }

    /// <summary>
    /// Guard with custom condition
    /// </summary>
    public static T Against<T>(
        T value,
        Func<T, bool> predicate,
        string errorMessage,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (predicate(value))
        {
            throw new ArgumentException(errorMessage, paramName);
        }

        return value;
    }

    /// <summary>
    /// Guard with custom validation exception
    /// </summary>
    public static T AgainstInvalid<T>(
        T value,
        Func<T, bool> predicate,
        string errorMessage,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
        if (!predicate(value))
        {
            var errors = new Dictionary<string, string[]>
            {
                { paramName ?? "value", new[] { errorMessage } }
            };
            throw new ValidationException(errors);
        }

        return value;
    }

    /// <summary>
    /// Requires a condition to be true
    /// </summary>
    public static void Requires(
        bool condition,
        string errorMessage)
    {
        if (!condition)
        {
            throw new InvalidOperationException(errorMessage);
        }
    }

    /// <summary>
    /// Requires a condition to be true with custom exception
    /// </summary>
    public static void Requires<TException>(
        bool condition,
        string errorMessage)
        where TException : Exception
    {
        if (!condition)
        {
            var exception = (TException?)Activator.CreateInstance(typeof(TException), errorMessage);
            throw exception ?? new InvalidOperationException(errorMessage);
        }
    }
}
