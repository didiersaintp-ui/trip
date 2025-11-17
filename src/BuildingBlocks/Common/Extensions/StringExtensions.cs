using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BuildingBlocks.Common.Extensions;

/// <summary>
/// Extension methods for string manipulation
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Check if string is null, empty or whitespace
    /// </summary>
    public static bool IsNullOrWhiteSpace(this string? value)
    {
        return string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Check if string is null or empty
    /// </summary>
    public static bool IsNullOrEmpty(this string? value)
    {
        return string.IsNullOrEmpty(value);
    }

    /// <summary>
    /// Check if string has a value (not null, empty or whitespace)
    /// </summary>
    public static bool HasValue(this string? value)
    {
        return !string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Truncate string to specified length
    /// </summary>
    public static string Truncate(this string value, int maxLength, string suffix = "...")
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            return value;

        var truncatedLength = maxLength - suffix.Length;
        return truncatedLength <= 0 ? value : value[..truncatedLength] + suffix;
    }

    /// <summary>
    /// Convert string to Title Case
    /// </summary>
    public static string ToTitleCase(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(value.ToLower());
    }

    /// <summary>
    /// Convert string to camelCase
    /// </summary>
    public static string ToCamelCase(this string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 2)
            return value;

        return char.ToLowerInvariant(value[0]) + value[1..];
    }

    /// <summary>
    /// Convert string to PascalCase
    /// </summary>
    public static string ToPascalCase(this string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 2)
            return value;

        return char.ToUpperInvariant(value[0]) + value[1..];
    }

    /// <summary>
    /// Convert string to snake_case
    /// </summary>
    public static string ToSnakeCase(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var pattern = new Regex(@"[A-Z]{2,}(?=[A-Z][a-z]+[0-9]*|\b)|[A-Z]?[a-z]+[0-9]*|[A-Z]|[0-9]+");
        return string.Join("_", pattern.Matches(value)).ToLower();
    }

    /// <summary>
    /// Convert string to kebab-case
    /// </summary>
    public static string ToKebabCase(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var pattern = new Regex(@"[A-Z]{2,}(?=[A-Z][a-z]+[0-9]*|\b)|[A-Z]?[a-z]+[0-9]*|[A-Z]|[0-9]+");
        return string.Join("-", pattern.Matches(value)).ToLower();
    }

    /// <summary>
    /// Remove diacritics (accents) from string
    /// </summary>
    public static string RemoveDiacritics(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var normalizedString = value.Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (var c in normalizedString)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }

        return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Generate a slug from string (URL-friendly version)
    /// </summary>
    public static string ToSlug(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var slug = value.RemoveDiacritics().ToLower();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-").Trim();
        slug = Regex.Replace(slug, @"-+", "-");

        return slug;
    }

    /// <summary>
    /// Mask sensitive data (email, phone, etc.)
    /// </summary>
    public static string Mask(this string value, int visibleStart = 2, int visibleEnd = 2, char maskChar = '*')
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length <= visibleStart + visibleEnd)
            return value;

        var start = value[..visibleStart];
        var end = value[^visibleEnd..];
        var masked = new string(maskChar, value.Length - visibleStart - visibleEnd);

        return $"{start}{masked}{end}";
    }

    /// <summary>
    /// Validate if string is a valid email
    /// </summary>
    public static bool IsValidEmail(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        try
        {
            var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
            return regex.IsMatch(value);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Get first N characters
    /// </summary>
    public static string Left(this string value, int length)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return value.Length <= length ? value : value[..length];
    }

    /// <summary>
    /// Get last N characters
    /// </summary>
    public static string Right(this string value, int length)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return value.Length <= length ? value : value[^length..];
    }

    /// <summary>
    /// Replace multiple spaces with single space
    /// </summary>
    public static string NormalizeWhitespace(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        return Regex.Replace(value, @"\s+", " ").Trim();
    }

    /// <summary>
    /// Convert to Base64 string
    /// </summary>
    public static string ToBase64(this string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        var bytes = Encoding.UTF8.GetBytes(value);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Convert from Base64 string
    /// </summary>
    public static string FromBase64(this string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        var bytes = Convert.FromBase64String(value);
        return Encoding.UTF8.GetString(bytes);
    }
}
