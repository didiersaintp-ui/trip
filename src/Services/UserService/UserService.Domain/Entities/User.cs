using System;
using System.Collections.Generic;

namespace UserService.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTime DateOfBirth { get; private set; }
    public bool IsEmailConfirmed { get; private set; }
    public bool IsPhoneConfirmed { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public string? AnonymizedReason { get; private set; }

    // Audit trail
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? LastLoginAt { get; private set; }

    // Navigation properties
    public virtual UserPreferences? Preferences { get; private set; }
    public virtual AccessibilityPreferences? AccessibilityPreferences { get; private set; }
    public virtual ICollection<FavoriteAddress> FavoriteAddresses { get; private set; }
    public virtual ICollection<RefreshToken> RefreshTokens { get; private set; }

    private User()
    {
        FavoriteAddresses = new List<FavoriteAddress>();
        RefreshTokens = new List<RefreshToken>();
    }

    public User(
        string email,
        string passwordHash,
        string firstName,
        string lastName,
        DateTime dateOfBirth,
        string? phoneNumber = null)
    {
        Id = Guid.NewGuid();
        Email = email;
        PasswordHash = passwordHash;
        FirstName = firstName;
        LastName = lastName;
        DateOfBirth = dateOfBirth;
        PhoneNumber = phoneNumber;
        IsEmailConfirmed = false;
        IsPhoneConfirmed = false;
        IsActive = true;
        IsDeleted = false;
        CreatedAt = DateTime.UtcNow;

        FavoriteAddresses = new List<FavoriteAddress>();
        RefreshTokens = new List<RefreshToken>();
    }

    public void UpdateProfile(string firstName, string lastName, string? phoneNumber)
    {
        FirstName = firstName;
        LastName = lastName;
        PhoneNumber = phoneNumber;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ConfirmEmail()
    {
        IsEmailConfirmed = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ConfirmPhone()
    {
        IsPhoneConfirmed = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateLastLogin()
    {
        LastLoginAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    // RGPD: Soft delete with anonymization
    public void AnonymizeAndDelete(string reason)
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        AnonymizedReason = reason;

        // Anonymize personal data
        Email = $"deleted-{Id}@anonymized.local";
        FirstName = "Anonymized";
        LastName = "User";
        PhoneNumber = null;
        PasswordHash = string.Empty;

        UpdatedAt = DateTime.UtcNow;
    }

    public void SetPreferences(UserPreferences preferences)
    {
        Preferences = preferences;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetAccessibilityPreferences(AccessibilityPreferences accessibilityPreferences)
    {
        AccessibilityPreferences = accessibilityPreferences;
        UpdatedAt = DateTime.UtcNow;
    }
}
