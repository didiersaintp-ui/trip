using System;

namespace UserService.Application.DTOs;

public record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    DateTime DateOfBirth,
    bool IsEmailConfirmed,
    bool IsPhoneConfirmed,
    DateTime CreatedAt,
    DateTime? LastLoginAt);
