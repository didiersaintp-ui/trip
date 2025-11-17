using System;
using MediatR;

namespace UserService.Application.Commands;

public record DeleteUserCommand(
    Guid UserId,
    string Reason) : IRequest<Unit>;
