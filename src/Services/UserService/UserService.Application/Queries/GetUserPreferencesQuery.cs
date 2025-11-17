using System;
using MediatR;
using UserService.Application.DTOs;

namespace UserService.Application.Queries;

public record GetUserPreferencesQuery(Guid UserId) : IRequest<UserPreferencesDto>;
