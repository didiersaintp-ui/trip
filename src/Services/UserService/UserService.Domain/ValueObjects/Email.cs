using System;
using System.Text.RegularExpressions;

namespace UserService.Domain.ValueObjects;

public class Email
{
    private static readonly Regex EmailRegex = new(
        @"^[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string Value { get; private set; }

    private Email() { }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Email cannot be empty", nameof(value));
        }

        var normalizedEmail = value.Trim().ToLowerInvariant();

        if (!EmailRegex.IsMatch(normalizedEmail))
        {
            throw new ArgumentException("Invalid email format", nameof(value));
        }

        if (normalizedEmail.Length > 254) // RFC 5321
        {
            throw new ArgumentException("Email address is too long", nameof(value));
        }

        Value = normalizedEmail;
    }

    public static Email Create(string value)
    {
        return new Email(value);
    }

    public static bool IsValid(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalizedEmail = value.Trim().ToLowerInvariant();
        return EmailRegex.IsMatch(normalizedEmail) && normalizedEmail.Length <= 254;
    }

    public override string ToString() => Value;

    public override bool Equals(object? obj)
    {
        if (obj is Email email)
        {
            return Value.Equals(email.Value, StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    public override int GetHashCode() => Value.GetHashCode();

    public static implicit operator string(Email email) => email.Value;
}
