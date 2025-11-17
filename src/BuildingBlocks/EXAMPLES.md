# Exemples d'utilisation des BuildingBlocks

## Exemple complet : Service de gestion des utilisateurs

### 1. Définition des entités

```csharp
// Domain/Entities/User.cs
using BuildingBlocks.Common.Entities;
using BuildingBlocks.Common.Guards;

public class User : AggregateRoot
{
    public Email Email { get; private set; }
    public string Name { get; private set; }
    public UserStatus Status { get; private set; }

    private User() { } // Pour EF Core

    public User(Email email, string name)
    {
        Id = Guid.NewGuid();
        Email = Guard.AgainstNull(email, nameof(email));
        Name = Guard.AgainstNullOrEmpty(name, nameof(name));
        Status = UserStatus.Active;

        AddDomainEvent(new UserCreatedDomainEvent(Id, email.Value, name));
    }

    public void UpdateEmail(Email newEmail)
    {
        Guard.AgainstNull(newEmail, nameof(newEmail));

        if (Email.Equals(newEmail))
            return;

        var oldEmail = Email;
        Email = newEmail;

        MarkAsModified();
        AddDomainEvent(new UserEmailChangedDomainEvent(Id, oldEmail.Value, newEmail.Value));
    }

    public void Deactivate()
    {
        if (Status == UserStatus.Inactive)
            return;

        Status = UserStatus.Inactive;
        MarkAsModified();
        AddDomainEvent(new UserDeactivatedDomainEvent(Id));
    }
}

// Domain/ValueObjects/Email.cs
using BuildingBlocks.Common.Entities;
using BuildingBlocks.Common.Extensions;

public class Email : ValueObject
{
    public string Value { get; }

    private Email() { } // Pour EF Core

    public Email(string value)
    {
        if (!value.IsValidEmail())
            throw new ArgumentException("Invalid email format", nameof(value));

        Value = value.ToLower();
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public static implicit operator string(Email email) => email.Value;
    public static explicit operator Email(string value) => new(value);

    public override string ToString() => Value;
}

public enum UserStatus
{
    Active,
    Inactive,
    Suspended
}
```

### 2. Événements de domaine

```csharp
// Domain/Events/UserCreatedDomainEvent.cs
using BuildingBlocks.Common.Entities;

public record UserCreatedDomainEvent : DomainEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string Name { get; init; }

    public UserCreatedDomainEvent(Guid userId, string email, string name)
    {
        UserId = userId;
        Email = email;
        Name = name;
    }
}

// Domain/Events/UserEmailChangedDomainEvent.cs
public record UserEmailChangedDomainEvent : DomainEvent
{
    public Guid UserId { get; init; }
    public string OldEmail { get; init; }
    public string NewEmail { get; init; }

    public UserEmailChangedDomainEvent(Guid userId, string oldEmail, string newEmail)
    {
        UserId = userId;
        OldEmail = oldEmail;
        NewEmail = newEmail;
    }
}
```

### 3. Événements d'intégration

```csharp
// Integration/Events/UserCreatedIntegrationEvent.cs
using BuildingBlocks.EventBus.Abstractions;

public record UserCreatedIntegrationEvent : IntegrationEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string Name { get; init; }

    public UserCreatedIntegrationEvent(Guid userId, string email, string name)
    {
        UserId = userId;
        Email = email;
        Name = name;
    }
}

// Integration/EventHandlers/UserCreatedIntegrationEventHandler.cs
using BuildingBlocks.EventBus.Abstractions;
using BuildingBlocks.Infrastructure.Telemetry;

public class UserCreatedIntegrationEventHandler
    : IIntegrationEventHandler<UserCreatedIntegrationEvent>
{
    private readonly ILogger<UserCreatedIntegrationEventHandler> _logger;
    private readonly IEmailService _emailService;

    public async Task HandleAsync(
        UserCreatedIntegrationEvent @event,
        CancellationToken cancellationToken)
    {
        await ActivityHelper.ExecuteInActivityAsync(
            "HandleUserCreated",
            async () =>
            {
                ActivityHelper.AddTags(
                    ("user.id", @event.UserId),
                    ("user.email", @event.Email));

                _logger.LogInformation(
                    "Sending welcome email to new user {UserId}",
                    @event.UserId);

                await _emailService.SendWelcomeEmailAsync(
                    @event.Email,
                    @event.Name,
                    cancellationToken);
            });
    }
}
```

### 4. Application Service avec Result Pattern

```csharp
// Application/Services/UserService.cs
using BuildingBlocks.Common.Exceptions;
using BuildingBlocks.Common.Results;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.EventBus.Abstractions;
using BuildingBlocks.Infrastructure.Telemetry;

public class UserService
{
    private readonly IRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;
    private readonly IEventBus _eventBus;
    private readonly ILogger<UserService> _logger;

    public async Task<Result<UserDto>> CreateUserAsync(
        CreateUserCommand command,
        CancellationToken cancellationToken = default)
    {
        return await ActivityHelper.ExecuteInActivityAsync(
            "UserService.CreateUser",
            async () =>
            {
                ActivityHelper.AddTags(
                    ("user.email", command.Email),
                    ("user.name", command.Name));

                try
                {
                    // Vérifier si l'email existe déjà
                    var emailExists = await _userRepository.AnyAsync(
                        u => u.Email.Value == command.Email,
                        cancellationToken);

                    if (emailExists)
                    {
                        return Result<UserDto>.Failure(
                            "USER_EMAIL_EXISTS",
                            $"A user with email '{command.Email}' already exists.");
                    }

                    // Créer l'utilisateur
                    var email = new Email(command.Email);
                    var user = new User(email, command.Name);

                    await _userRepository.AddAsync(user, cancellationToken);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    ActivityHelper.AddTag("user.id", user.Id);

                    // Publier l'événement d'intégration
                    var integrationEvent = new UserCreatedIntegrationEvent(
                        user.Id,
                        user.Email.Value,
                        user.Name);

                    await _eventBus.PublishAsync(integrationEvent, cancellationToken);

                    // Invalider le cache si nécessaire
                    await _cache.RemoveByPatternAsync("User:list:*", cancellationToken);

                    var userDto = MapToDto(user);
                    return Result<UserDto>.Success(userDto);
                }
                catch (ArgumentException ex)
                {
                    ActivityHelper.RecordException(ex);
                    return Result<UserDto>.Failure("VALIDATION_ERROR", ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating user");
                    ActivityHelper.RecordException(ex);
                    return Result<UserDto>.Failure(
                        "INTERNAL_ERROR",
                        "An error occurred while creating the user.");
                }
            });
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await ActivityHelper.ExecuteInActivityAsync(
            "UserService.GetUserById",
            async () =>
            {
                ActivityHelper.AddTag("user.id", userId);

                var cacheKey = CacheServiceExtensions.GenerateEntityCacheKey<User>(userId);

                var user = await _cache.GetOrCreateAsync(
                    cacheKey,
                    async () => await _userRepository.GetByIdAsync(userId, cancellationToken),
                    absoluteExpiration: TimeSpan.FromMinutes(30),
                    cancellationToken: cancellationToken);

                if (user == null)
                {
                    return Result<UserDto>.Failure(
                        Error.NotFound($"User with ID '{userId}' was not found."));
                }

                var userDto = MapToDto(user);
                return Result<UserDto>.Success(userDto);
            });
    }

    public async Task<Result<PagedResult<UserDto>>> GetUsersAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return await ActivityHelper.ExecuteInActivityAsync(
            "UserService.GetUsers",
            async () =>
            {
                ActivityHelper.AddTags(
                    ("page.number", pageNumber),
                    ("page.size", pageSize));

                var cacheKey = CacheServiceExtensions.GenerateListCacheKey<User>(
                    $"page:{pageNumber}:size:{pageSize}");

                var pagedResult = await _cache.GetOrCreateAsync(
                    cacheKey,
                    async () =>
                    {
                        var query = _userRepository
                            .AsQueryable()
                            .Where(u => u.Status == UserStatus.Active)
                            .OrderBy(u => u.Name);

                        return await query.GetPagedAsync(
                            pageNumber,
                            pageSize,
                            cancellationToken);
                    },
                    absoluteExpiration: TimeSpan.FromMinutes(10),
                    cancellationToken: cancellationToken);

                var userDtos = pagedResult.Items.Select(MapToDto).ToList();

                var result = PagedResult<UserDto>.Create(
                    userDtos,
                    pagedResult.PageNumber,
                    pagedResult.PageSize,
                    pagedResult.TotalCount);

                return Result<PagedResult<UserDto>>.Success(result);
            });
    }

    public async Task<Result> UpdateUserEmailAsync(
        Guid userId,
        string newEmail,
        CancellationToken cancellationToken = default)
    {
        return await ActivityHelper.ExecuteInActivityAsync(
            "UserService.UpdateUserEmail",
            async () =>
            {
                ActivityHelper.AddTags(
                    ("user.id", userId),
                    ("new.email", newEmail));

                try
                {
                    var user = await _userRepository.GetByIdAsync(userId, cancellationToken);

                    if (user == null)
                    {
                        return Result.Failure(
                            Error.NotFound($"User with ID '{userId}' was not found."));
                    }

                    var email = new Email(newEmail);
                    user.UpdateEmail(email);

                    _userRepository.Update(user);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Invalider le cache
                    var cacheKey = CacheServiceExtensions.GenerateEntityCacheKey<User>(userId);
                    await _cache.RemoveAsync(cacheKey, cancellationToken);

                    return Result.Success();
                }
                catch (ArgumentException ex)
                {
                    ActivityHelper.RecordException(ex);
                    return Result.Failure("VALIDATION_ERROR", ex.Message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating user email");
                    ActivityHelper.RecordException(ex);
                    return Result.Failure(
                        "INTERNAL_ERROR",
                        "An error occurred while updating the user email.");
                }
            });
    }

    private static UserDto MapToDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Email = user.Email.Value,
            Name = user.Name,
            Status = user.Status.ToString(),
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }
}

// DTOs
public record CreateUserCommand
{
    public string Email { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

public record UserDto
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
```

### 5. API Controller

```csharp
// API/Controllers/UsersController.cs
using Microsoft.AspNetCore.Mvc;
using BuildingBlocks.Common.Results;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly UserService _userService;

    [HttpPost]
    public async Task<IActionResult> CreateUser(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _userService.CreateUserAsync(command, cancellationToken);

        return result.Match(
            onSuccess: user => CreatedAtAction(
                nameof(GetUser),
                new { id = user.Id },
                user),
            onFailure: error => error.Code switch
            {
                "USER_EMAIL_EXISTS" => Conflict(new { error = error.Message }),
                "VALIDATION_ERROR" => BadRequest(new { error = error.Message }),
                _ => StatusCode(500, new { error = error.Message })
            });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUser(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await _userService.GetUserByIdAsync(id, cancellationToken);

        return result.Match(
            onSuccess: user => Ok(user),
            onFailure: error => error.Code == "NOT_FOUND"
                ? NotFound(new { error = error.Message })
                : StatusCode(500, new { error = error.Message }));
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _userService.GetUsersAsync(
            page,
            pageSize,
            cancellationToken);

        return result.Match(
            onSuccess: pagedResult => Ok(new
            {
                items = pagedResult.Items,
                pagination = new
                {
                    pageNumber = pagedResult.PageNumber,
                    pageSize = pagedResult.PageSize,
                    totalCount = pagedResult.TotalCount,
                    totalPages = pagedResult.TotalPages,
                    hasPreviousPage = pagedResult.HasPreviousPage,
                    hasNextPage = pagedResult.HasNextPage
                }
            }),
            onFailure: error => StatusCode(500, new { error = error.Message }));
    }

    [HttpPut("{id:guid}/email")]
    public async Task<IActionResult> UpdateUserEmail(
        Guid id,
        [FromBody] UpdateEmailCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _userService.UpdateUserEmailAsync(
            id,
            command.Email,
            cancellationToken);

        return result.Match(
            onSuccess: () => NoContent(),
            onFailure: error => error.Code switch
            {
                "NOT_FOUND" => NotFound(new { error = error.Message }),
                "VALIDATION_ERROR" => BadRequest(new { error = error.Message }),
                _ => StatusCode(500, new { error = error.Message })
            });
    }
}

public record UpdateEmailCommand
{
    public string Email { get; init; } = string.Empty;
}
```

### 6. Configuration complète (Program.cs)

```csharp
var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Logging.AddConsole();

// Infrastructure
builder.Services.AddInfrastructure<ApplicationDbContext>(
    builder.Configuration,
    builder.Configuration.GetConnectionString("DefaultConnection")!,
    builder.Configuration.GetConnectionString("Redis")!);

// Event Bus
builder.Services.AddRabbitMQEventBus(
    builder.Configuration,
    builder.Configuration.GetConnectionString("RabbitMQ")!);

// Repositories
builder.Services.AddRepository<User>();

// Services
builder.Services.AddScoped<UserService>();

// Event Handlers
builder.Services.SubscribeToIntegrationEvent<
    UserCreatedIntegrationEvent,
    UserCreatedIntegrationEventHandler>();

// Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Health Checks
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// Event Bus
var eventBus = app.Services.GetRequiredService<IEventBus>();
eventBus.StartConsuming();
app.Services.ConfigureEventBusSubscriptions();

app.Run();
```

### 7. Configuration (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=maas_users;Username=postgres;Password=postgres",
    "Redis": "localhost:6379",
    "RabbitMQ": "amqp://guest:guest@localhost:5672"
  },
  "RabbitMQ": {
    "ExchangeName": "maas_event_bus",
    "QueueName": "user-service",
    "PrefetchCount": 1,
    "RetryCount": 5
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  }
}
```

## Scénarios d'utilisation

### Scénario 1 : Créer un utilisateur avec validation

```http
POST /api/users
Content-Type: application/json

{
  "email": "john.doe@example.com",
  "name": "John Doe"
}

Response 201 Created:
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "john.doe@example.com",
  "name": "John Doe",
  "status": "Active",
  "createdAt": "2025-11-16T10:30:00Z",
  "updatedAt": null
}
```

### Scénario 2 : Email invalide

```http
POST /api/users
Content-Type: application/json

{
  "email": "invalid-email",
  "name": "John Doe"
}

Response 400 Bad Request:
{
  "error": "Invalid email format"
}
```

### Scénario 3 : Email déjà existant

```http
POST /api/users
Content-Type: application/json

{
  "email": "john.doe@example.com",
  "name": "Jane Doe"
}

Response 409 Conflict:
{
  "error": "A user with email 'john.doe@example.com' already exists."
}
```

### Scénario 4 : Pagination

```http
GET /api/users?page=1&pageSize=10

Response 200 OK:
{
  "items": [...],
  "pagination": {
    "pageNumber": 1,
    "pageSize": 10,
    "totalCount": 42,
    "totalPages": 5,
    "hasPreviousPage": false,
    "hasNextPage": true
  }
}
```

## Points clés

1. **Séparation des préoccupations** : Domain, Application, Infrastructure
2. **Pattern Result** : Pas d'exceptions pour le flux métier
3. **Value Objects** : Email avec validation intégrée
4. **Aggregate Root** : User avec événements de domaine
5. **Cache** : Redis pour améliorer les performances
6. **Event Bus** : Communication asynchrone entre services
7. **OpenTelemetry** : Traçage distribué automatique
8. **Health Checks** : Monitoring de la santé du service
9. **Repository Pattern** : Abstraction de l'accès aux données
10. **Unit of Work** : Gestion des transactions
