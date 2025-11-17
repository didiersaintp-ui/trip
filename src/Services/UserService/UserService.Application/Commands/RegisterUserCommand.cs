using System;
using MediatR;
using UserService.Application.DTOs;

namespace UserService.Application.Commands;

public record RegisterUserCommand(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    DateTime DateOfBirth,
    string? PhoneNumber = null) : IRequest<UserDto>;
