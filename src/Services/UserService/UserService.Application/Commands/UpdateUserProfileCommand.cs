using System;
using MediatR;
using UserService.Application.DTOs;

namespace UserService.Application.Commands;

public record UpdateUserProfileCommand(
    Guid UserId,
    string FirstName,
    string LastName,
    string? PhoneNumber) : IRequest<UserDto>;
