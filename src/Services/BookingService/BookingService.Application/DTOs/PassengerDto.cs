using BookingService.Domain.ValueObjects;

namespace BookingService.Application.DTOs;

public class PassengerDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime DateOfBirth { get; set; }
    public PassengerType Type { get; set; }
    public string? DiscountCardNumber { get; set; }
}

public class CreatePassengerDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime DateOfBirth { get; set; }
    public PassengerType Type { get; set; }
    public string? DiscountCardNumber { get; set; }
}
