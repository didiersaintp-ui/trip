using MediatR;

namespace UserService.Application.Commands;

public record LogoutCommand(
    string RefreshToken,
    string? IpAddress = null) : IRequest<Unit>;
