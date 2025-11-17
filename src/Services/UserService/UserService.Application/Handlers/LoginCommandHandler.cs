using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.Commands;
using UserService.Application.DTOs;
using UserService.Domain.Services;

namespace UserService.Application.Handlers;

public class LoginCommandHandler : IRequestHandler<LoginCommand, TokenDto>
{
    private readonly IAuthenticationService _authenticationService;

    public LoginCommandHandler(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    public async Task<TokenDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var (accessToken, refreshToken) = await _authenticationService.AuthenticateAsync(
            request.Email,
            request.Password,
            request.IpAddress,
            cancellationToken);

        return new TokenDto(
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddMinutes(15), // Access token expires in 15 minutes
            "Bearer");
    }
}
