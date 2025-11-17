using MediatR;
using UserService.Application.DTOs;

namespace UserService.Application.Commands;

public record LoginCommand(
    string Email,
    string Password,
    string? IpAddress = null) : IRequest<TokenDto>;
