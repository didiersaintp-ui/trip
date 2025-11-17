using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using UserService.Application.Commands;
using UserService.Domain.Repositories;

namespace UserService.Application.Handlers;

public class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, Unit>
{
    private readonly IUserRepository _userRepository;

    public DeleteUserCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Unit> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new Exception("User not found");

        // RGPD: Soft delete with anonymization
        user.AnonymizeAndDelete(request.Reason);
        await _userRepository.UpdateAsync(user, cancellationToken);

        // Revoke all refresh tokens
        await _userRepository.RevokeAllUserRefreshTokensAsync(
            request.UserId,
            "Account deleted",
            cancellationToken);

        return Unit.Value;
    }
}
