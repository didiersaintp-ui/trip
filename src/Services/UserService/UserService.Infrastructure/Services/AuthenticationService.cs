using System;
using System.Threading;
using System.Threading.Tasks;
using UserService.Domain.Entities;
using UserService.Domain.Repositories;
using UserService.Domain.Services;
using UserService.Domain.ValueObjects;

namespace UserService.Infrastructure.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtTokenService _jwtTokenService;

    public AuthenticationService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        JwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<(string AccessToken, string RefreshToken)> AuthenticateAsync(
        string email,
        string password,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password");

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Account is inactive");
        }

        if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password");
        }

        // Update last login
        user.UpdateLastLogin();
        await _userRepository.UpdateAsync(user, cancellationToken);

        // Generate tokens
        var accessToken = _jwtTokenService.GenerateAccessToken(user);
        var refreshTokenString = _jwtTokenService.GenerateRefreshToken();

        // Save refresh token
        var refreshToken = new RefreshToken(
            user.Id,
            refreshTokenString,
            DateTime.UtcNow.AddDays(7), // 7 days expiration
            ipAddress);

        await _userRepository.AddRefreshTokenAsync(refreshToken, cancellationToken);

        return (accessToken, refreshTokenString);
    }

    public async Task<(string AccessToken, string RefreshToken)> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var token = await _userRepository.GetRefreshTokenAsync(refreshToken, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid refresh token");

        if (!token.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token is not active");
        }

        var user = token.User;

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Account is inactive");
        }

        // Generate new tokens
        var accessToken = _jwtTokenService.GenerateAccessToken(user);
        var newRefreshTokenString = _jwtTokenService.GenerateRefreshToken();

        // Revoke old refresh token
        token.Revoke(ipAddress, "Replaced by new token", newRefreshTokenString);

        // Save new refresh token
        var newRefreshToken = new RefreshToken(
            user.Id,
            newRefreshTokenString,
            DateTime.UtcNow.AddDays(7),
            ipAddress);

        await _userRepository.AddRefreshTokenAsync(newRefreshToken, cancellationToken);

        return (accessToken, newRefreshTokenString);
    }

    public async Task RevokeTokenAsync(
        string refreshToken,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        await _userRepository.RevokeRefreshTokenAsync(refreshToken, ipAddress, "Revoked by user", cancellationToken);
    }

    public async Task<User> RegisterAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        DateTime dateOfBirth,
        string? phoneNumber = null,
        CancellationToken cancellationToken = default)
    {
        // Validate email
        var emailValue = Email.Create(email);

        // Validate password
        var passwordValue = Password.Create(password);

        // Check if user already exists
        if (await _userRepository.EmailExistsAsync(emailValue, cancellationToken))
        {
            throw new InvalidOperationException("Email is already registered");
        }

        // Hash password
        var passwordHash = _passwordHasher.HashPassword(passwordValue);

        // Create user
        var user = new User(
            emailValue,
            passwordHash,
            firstName,
            lastName,
            dateOfBirth,
            phoneNumber);

        // Create default preferences
        var preferences = new UserPreferences(user.Id);
        user.SetPreferences(preferences);

        var accessibilityPreferences = new AccessibilityPreferences(user.Id);
        user.SetAccessibilityPreferences(accessibilityPreferences);

        // Save user
        await _userRepository.AddAsync(user, cancellationToken);

        return user;
    }

    public Task<bool> ValidatePasswordAsync(User user, string password)
    {
        var isValid = _passwordHasher.VerifyPassword(password, user.PasswordHash);
        return Task.FromResult(isValid);
    }
}
