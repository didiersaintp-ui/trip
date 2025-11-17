using MediatR;

namespace UserService.Application.Commands;

public record ResetPasswordCommand(
    string Email,
    string ResetToken,
    string NewPassword) : IRequest<Unit>;
