using System;
using System.Threading;
using System.Threading.Tasks;
using UserService.Domain.Entities;

namespace UserService.Domain.Services;

public interface IAuthenticationService
{
    Task<(string AccessToken, string RefreshToken)> AuthenticateAsync(
        string email,
        string password,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    Task<(string AccessToken, string RefreshToken)> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    Task RevokeTokenAsync(
        string refreshToken,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    Task<User> RegisterAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        DateTime dateOfBirth,
        string? phoneNumber = null,
        CancellationToken cancellationToken = default);

    Task<bool> ValidatePasswordAsync(User user, string password);
}
