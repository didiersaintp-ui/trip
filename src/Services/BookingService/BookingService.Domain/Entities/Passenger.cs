using BookingService.Domain.ValueObjects;

namespace BookingService.Domain.Entities;

/// <summary>
/// Represents a passenger in a booking
/// </summary>
public class Passenger
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTime DateOfBirth { get; private set; }
    public PassengerType Type { get; private set; }
    public string? DiscountCardNumber { get; private set; } // For student, senior, etc.
    public Guid BookingId { get; private set; }

    // Navigation property
    public Booking Booking { get; private set; } = null!;

    private Passenger() { } // EF Core

    public Passenger(
        string firstName,
        string lastName,
        string email,
        DateTime dateOfBirth,
        PassengerType type,
        string? phoneNumber = null,
        string? discountCardNumber = null)
    {
        Id = Guid.NewGuid();
        FirstName = firstName ?? throw new ArgumentNullException(nameof(firstName));
        LastName = lastName ?? throw new ArgumentNullException(nameof(lastName));
        Email = email ?? throw new ArgumentNullException(nameof(email));
        DateOfBirth = dateOfBirth;
        Type = type;
        PhoneNumber = phoneNumber;
        DiscountCardNumber = discountCardNumber;

        ValidatePassenger();
    }

    public int GetAge()
    {
        var today = DateTime.Today;
        var age = today.Year - DateOfBirth.Year;
        if (DateOfBirth.Date > today.AddYears(-age)) age--;
        return age;
    }

    public void UpdateContactInfo(string email, string? phoneNumber)
    {
        Email = email ?? throw new ArgumentNullException(nameof(email));
        PhoneNumber = phoneNumber;
    }

    private void ValidatePassenger()
    {
        if (string.IsNullOrWhiteSpace(FirstName))
            throw new ArgumentException("First name is required", nameof(FirstName));

        if (string.IsNullOrWhiteSpace(LastName))
            throw new ArgumentException("Last name is required", nameof(LastName));

        if (string.IsNullOrWhiteSpace(Email))
            throw new ArgumentException("Email is required", nameof(Email));

        if (DateOfBirth > DateTime.Today)
            throw new ArgumentException("Date of birth cannot be in the future", nameof(DateOfBirth));

        // Validate passenger type matches age
        var age = GetAge();
        switch (Type)
        {
            case PassengerType.Infant when age > 3:
                throw new ArgumentException("Infant must be 0-3 years old");
            case PassengerType.Child when (age < 4 || age > 11):
                throw new ArgumentException("Child must be 4-11 years old");
            case PassengerType.Youth when (age < 12 || age > 25):
                throw new ArgumentException("Youth must be 12-25 years old");
            case PassengerType.Senior when age < 65:
                throw new ArgumentException("Senior must be 65+ years old");
        }
    }
}
