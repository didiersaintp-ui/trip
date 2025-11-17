using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.Commands;
using UserService.Application.DTOs;
using UserService.Domain.Services;

namespace UserService.Application.Handlers;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, TokenDto>
{
    private readonly IAuthenticationService _authenticationService;

    public RefreshTokenCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    public async Task<TokenDto> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var (accessToken, refreshToken) = await _authenticationService.RefreshTokenAsync(
            request.RefreshToken,
            request.IpAddress,
            cancellationToken);

        return new TokenDto(
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddMinutes(15),
            "Bearer");
    }
}
