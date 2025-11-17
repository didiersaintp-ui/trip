using System;
using System.Text.RegularExpressions;

namespace UserService.Domain.ValueObjects;

public class Password
{
    private static readonly Regex UppercaseRegex = new(@"[A-Z]", RegexOptions.Compiled);
    private static readonly Regex LowercaseRegex = new(@"[a-z]", RegexOptions.Compiled);
    private static readonly Regex DigitRegex = new(@"[0-9]", RegexOptions.Compiled);
    private static readonly Regex SpecialCharRegex = new(@"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\/?]", RegexOptions.Compiled);

    public string Value { get; private set; }

    private Password() { }

    public Password(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Password cannot be empty", nameof(value));
        }

        ValidatePasswordStrength(value);
        Value = value;
    }

    public static Password Create(string value)
    {
        return new Password(value);
    }

    public static void ValidatePasswordStrength(string password)
    {
        if (password.Length < 8)
        {
            throw new ArgumentException("Password must be at least 8 characters long");
        }

        if (password.Length > 128)
        {
            throw new ArgumentException("Password must not exceed 128 characters");
        }

        if (!UppercaseRegex.IsMatch(password))
        {
            throw new ArgumentException("Password must contain at least one uppercase letter");
        }

        if (!LowercaseRegex.IsMatch(password))
        {
            throw new ArgumentException("Password must contain at least one lowercase letter");
        }

        if (!DigitRegex.IsMatch(password))
        {
            throw new ArgumentException("Password must contain at least one digit");
        }

        if (!SpecialCharRegex.IsMatch(password))
        {
            throw new ArgumentException("Password must contain at least one special character");
        }
    }

    public static bool IsValid(string password)
    {
        try
        {
            ValidatePasswordStrength(password);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public override string ToString() => "***REDACTED***";

    public static implicit operator string(Password password) => password.Value;
}
