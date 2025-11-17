using System;
using MediatR;

namespace UserService.Application.Queries;

public record ExportUserDataQuery(Guid UserId) : IRequest<string>;
