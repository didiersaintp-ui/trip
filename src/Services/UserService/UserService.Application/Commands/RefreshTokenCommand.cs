using MediatR;
using UserService.Application.DTOs;

namespace UserService.Application.Commands;

public record RefreshTokenCommand(
    string RefreshToken,
    string? IpAddress = null) : IRequest<TokenDto>;
