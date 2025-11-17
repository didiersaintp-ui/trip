using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.Commands;
using UserService.Domain.Repositories;
using UserService.Domain.Services;
using UserService.Domain.ValueObjects;

namespace UserService.Application.Handlers;

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, Unit>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public ResetPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Unit> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // TODO: Validate reset token
        // TODO: Check token expiration
        // For now, this is a simplified implementation

        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken)
            ?? throw new Exception("User not found");

        if (!user.IsActive)
        {
            throw new Exception("Account is inactive");
        }

        // Validate new password
        var newPassword = Password.Create(request.NewPassword);

        // Hash new password
        var newPasswordHash = _passwordHasher.HashPassword(newPassword);

        // Update password
        user.UpdatePassword(newPasswordHash);
        await _userRepository.UpdateAsync(user, cancellationToken);

        // Revoke all refresh tokens for security
        await _userRepository.RevokeAllUserRefreshTokensAsync(
            user.Id,
            "Password reset",
            cancellationToken);

        return Unit.Value;
    }
}
