namespace UserService.Application.DTOs;

public record UpdateUserProfileDto(
    string FirstName,
    string LastName,
    string? PhoneNumber);
