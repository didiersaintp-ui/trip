using MediatR;

namespace UserService.Application.Commands;

public record ForgotPasswordCommand(string Email) : IRequest<Unit>;
