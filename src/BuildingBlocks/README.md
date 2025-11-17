# BuildingBlocks

Bibliothèques partagées pour le projet MaaS (Mobility as a Service) suivant les principes DDD et Clean Architecture.

## Projets

### 1. BuildingBlocks.Common

Bibliothèque de base contenant les abstractions et utilitaires communs.

#### Entités de base

- **BaseEntity** : Classe de base pour toutes les entités avec support d'audit automatique (CreatedAt, UpdatedAt, IsDeleted, etc.) et gestion de la concurrence optimiste (RowVersion)
- **AggregateRoot** : Classe de base pour les racines d'agrégats DDD avec support des événements de domaine
- **ValueObject** : Classe de base pour les objets de valeur DDD

```csharp
public class User : AggregateRoot
{
    public string Email { get; private set; }
    public string Name { get; private set; }

    public void UpdateEmail(string newEmail)
    {
        Email = newEmail;
        AddDomainEvent(new UserEmailChangedEvent(Id, newEmail));
    }
}
```

#### Exceptions personnalisées

- **DomainException** : Exception de base pour les erreurs métier
- **NotFoundException** : Entité non trouvée
- **ValidationException** : Erreur de validation
- **BusinessRuleException** : Violation de règle métier
- **ConflictException** : Conflit avec l'état actuel
- **UnauthorizedException** : Accès non autorisé

```csharp
throw NotFoundException.For<User>(userId);
throw new ValidationException()
    .WithError("Email", "Invalid email format")
    .WithError("Name", "Name is required");
```

#### Extensions

- **StringExtensions** : Extensions pour manipulation de chaînes
  - `IsNullOrWhiteSpace()`, `HasValue()`
  - `ToTitleCase()`, `ToCamelCase()`, `ToPascalCase()`, `ToSnakeCase()`, `ToKebabCase()`
  - `ToSlug()`, `Mask()`, `IsValidEmail()`
  - `ToBase64()`, `FromBase64()`

- **DateTimeExtensions** : Extensions pour manipulation de dates
  - `StartOfDay()`, `EndOfDay()`, `StartOfMonth()`, `EndOfMonth()`
  - `IsToday()`, `IsPast()`, `IsFuture()`, `IsWeekend()`
  - `ToRelativeTime()`, `AddBusinessDays()`
  - `ToUnixTimestamp()`, `FromUnixTimestamp()`

```csharp
var slug = "Hello World!".ToSlug(); // "hello-world"
var masked = "user@example.com".Mask(); // "us**********om"
var relative = DateTime.UtcNow.AddHours(-2).ToRelativeTime(); // "2 hours ago"
```

#### Guards

Clauses de garde pour validation défensive:

```csharp
Guard.AgainstNull(user, nameof(user));
Guard.AgainstNullOrEmpty(email, nameof(email));
Guard.AgainstNegativeOrZero(price, nameof(price));
Guard.AgainstInvalidEmail(email);
Guard.AgainstPastDate(bookingDate);
```

#### Pattern Result

Gestion d'erreurs sans exceptions:

```csharp
public Result<User> CreateUser(string email, string name)
{
    if (!email.IsValidEmail())
        return Result<User>.Failure("INVALID_EMAIL", "Email format is invalid");

    var user = new User(email, name);
    return Result<User>.Success(user);
}

// Utilisation
var result = CreateUser(email, name);
if (result.IsSuccess)
{
    var user = result.Value;
    // ...
}
else
{
    var error = result.Error;
    // ...
}

// Programmation fonctionnelle
var finalResult = result
    .Map(user => user.Id)
    .OnSuccess(id => Console.WriteLine($"User created with ID: {id}"))
    .OnFailure(error => Console.WriteLine($"Error: {error.Message}"));
```

### 2. BuildingBlocks.EventBus

Bibliothèque pour la communication asynchrone entre microservices via RabbitMQ.

#### Configuration

```csharp
// appsettings.json
{
  "RabbitMQ": {
    "ExchangeName": "maas_event_bus",
    "QueueName": "user-service",
    "PrefetchCount": 1,
    "RetryCount": 5
  }
}

// Program.cs
services.AddRabbitMQEventBus(
    configuration,
    "amqp://guest:guest@localhost:5672");

// Ou avec configuration personnalisée
services.AddRabbitMQEventBus(configuration, factory =>
{
    factory.HostName = "localhost";
    factory.Port = 5672;
    factory.UserName = "guest";
    factory.Password = "guest";
});
```

#### Créer un événement d'intégration

```csharp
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
```

#### Publier un événement

```csharp
public class UserService
{
    private readonly IEventBus _eventBus;

    public async Task CreateUserAsync(string email, string name)
    {
        var user = new User(email, name);
        await _repository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Publier l'événement
        var integrationEvent = new UserCreatedIntegrationEvent(
            user.Id, user.Email, user.Name);
        await _eventBus.PublishAsync(integrationEvent);
    }
}
```

#### Créer un handler d'événement

```csharp
public class UserCreatedIntegrationEventHandler
    : IIntegrationEventHandler<UserCreatedIntegrationEvent>
{
    private readonly ILogger _logger;

    public async Task HandleAsync(
        UserCreatedIntegrationEvent @event,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "User created: {UserId}, {Email}",
            @event.UserId, @event.Email);

        // Traiter l'événement...
    }
}
```

#### S'abonner à un événement

```csharp
// Enregistrer le handler
services.SubscribeToIntegrationEvent<
    UserCreatedIntegrationEvent,
    UserCreatedIntegrationEventHandler>();

// Démarrer la consommation
var eventBus = app.Services.GetRequiredService<IEventBus>();
eventBus.StartConsuming();

// Configurer les abonnements
app.Services.ConfigureEventBusSubscriptions();
```

### 3. BuildingBlocks.Infrastructure

Bibliothèque d'infrastructure avec support PostgreSQL, Redis et OpenTelemetry.

#### Configuration Database (PostgreSQL)

```csharp
services.AddPostgreSqlDbContext<ApplicationDbContext>(
    configuration.GetConnectionString("DefaultConnection"));

// Avec configuration personnalisée
services.AddPostgreSqlDbContext<ApplicationDbContext>(
    connectionString,
    options =>
    {
        options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    });
```

#### Utilisation du DbContext de base

```csharp
public class ApplicationDbContext : BaseDbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Booking> Bookings { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
```

#### Repository Pattern

```csharp
// Enregistrer un repository
services.AddRepository<User>();

// Utilisation
public class UserService
{
    private readonly IRepository<User> _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<User> GetUserAsync(Guid id)
    {
        return await _userRepository.GetByIdRequiredAsync(id);
    }

    public async Task<PagedResult<User>> GetUsersAsync(int page, int pageSize)
    {
        return await _userRepository
            .AsQueryable()
            .OrderBy(u => u.Name)
            .GetPagedAsync(page, pageSize);
    }

    public async Task CreateUserAsync(User user)
    {
        await _userRepository.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UpdateUserAsync(User user)
    {
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync();
    }
}
```

#### Transactions

```csharp
public async Task TransferBookingAsync(Guid bookingId, Guid newUserId)
{
    await _unitOfWork.BeginTransactionAsync();

    try
    {
        var booking = await _bookingRepository.GetByIdRequiredAsync(bookingId);
        var newUser = await _userRepository.GetByIdRequiredAsync(newUserId);

        booking.TransferTo(newUser);

        await _unitOfWork.SaveChangesAsync();
        await _unitOfWork.CommitTransactionAsync();
    }
    catch
    {
        await _unitOfWork.RollbackTransactionAsync();
        throw;
    }
}
```

#### Cache Redis

```csharp
// Configuration
services.AddRedisCache(
    configuration.GetConnectionString("Redis"),
    instanceName: "MaaS:");

// Utilisation
public class UserService
{
    private readonly ICacheService _cache;

    public async Task<User?> GetUserAsync(Guid id)
    {
        var cacheKey = CacheServiceExtensions.GenerateEntityCacheKey<User>(id);

        return await _cache.GetOrCreateAsync(
            cacheKey,
            async () => await _repository.GetByIdAsync(id),
            absoluteExpiration: TimeSpan.FromMinutes(30));
    }

    public async Task InvalidateUserCacheAsync(Guid id)
    {
        var cacheKey = CacheServiceExtensions.GenerateEntityCacheKey<User>(id);
        await _cache.RemoveAsync(cacheKey);
    }
}
```

#### OpenTelemetry

```csharp
public class UserService
{
    public async Task<User> CreateUserAsync(string email, string name)
    {
        return await ActivityHelper.ExecuteInActivityAsync(
            "UserService.CreateUser",
            async () =>
            {
                ActivityHelper.AddTags(
                    ("user.email", email),
                    ("user.name", name));

                var user = new User(email, name);
                await _repository.AddAsync(user);
                await _unitOfWork.SaveChangesAsync();

                ActivityHelper.AddTag("user.id", user.Id);

                return user;
            },
            ActivityKind.Internal);
    }
}
```

#### Health Checks

```csharp
// Configuration complète
services.AddInfrastructureHealthChecks<ApplicationDbContext>();

// Ou individuel
services.AddHealthChecks()
    .AddDatabaseHealthCheck<ApplicationDbContext>()
    .AddRedisHealthCheck()
    .AddRabbitMQHealthCheck();

// Endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
```

## Configuration complète

Exemple de configuration complète dans un microservice:

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// Infrastructure complète
builder.Services.AddInfrastructure<ApplicationDbContext>(
    builder.Configuration,
    builder.Configuration.GetConnectionString("DefaultConnection"),
    builder.Configuration.GetConnectionString("Redis"));

// Event Bus
builder.Services.AddRabbitMQEventBus(
    builder.Configuration,
    builder.Configuration.GetConnectionString("RabbitMQ"));

// Repositories
builder.Services.AddRepository<User>();
builder.Services.AddRepository<Booking>();

// Event Handlers
builder.Services.SubscribeToIntegrationEvent<
    UserCreatedIntegrationEvent,
    UserCreatedIntegrationEventHandler>();

var app = builder.Build();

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

## Technologies utilisées

- **.NET 8** avec C# 12
- **Entity Framework Core 8.0** pour PostgreSQL
- **RabbitMQ.Client 6.8** pour la messagerie
- **StackExchange.Redis 2.7** pour le cache
- **OpenTelemetry 1.8** pour l'observabilité
- **Polly 8.3** pour la résilience

## Best Practices

1. **Toujours utiliser le pattern Result** pour les opérations métier
2. **Valider les entrées** avec les Guards
3. **Utiliser les soft deletes** (IsDeleted) au lieu des suppressions physiques
4. **Implémenter les événements de domaine** dans les AggregateRoot
5. **Utiliser le cache** pour les données fréquemment lues
6. **Tracer les opérations critiques** avec OpenTelemetry
7. **Publier des événements d'intégration** après les opérations réussies
8. **Gérer les transactions** explicitement avec UnitOfWork
