# Architecture des BuildingBlocks MaaS

## Vue d'ensemble

Les BuildingBlocks fournissent une couche de fondation réutilisable pour tous les microservices du projet MaaS, suivant les principes de Domain-Driven Design (DDD) et Clean Architecture.

## Structure des projets

```
BuildingBlocks/
├── Common/                      # Bibliothèque de base
│   ├── Entities/               # Entités DDD
│   │   ├── BaseEntity.cs       # Entité de base avec audit
│   │   ├── AggregateRoot.cs    # Racine d'agrégat avec événements
│   │   └── ValueObject.cs      # Objet de valeur
│   ├── Exceptions/             # Exceptions personnalisées
│   │   ├── DomainException.cs
│   │   ├── NotFoundException.cs
│   │   ├── ValidationException.cs
│   │   ├── BusinessRuleException.cs
│   │   ├── ConflictException.cs
│   │   └── UnauthorizedException.cs
│   ├── Extensions/             # Extensions utilitaires
│   │   ├── StringExtensions.cs
│   │   └── DateTimeExtensions.cs
│   ├── Guards/                 # Validation défensive
│   │   └── Guard.cs
│   └── Results/                # Pattern Result
│       ├── Result.cs
│       └── ResultT.cs
│
├── EventBus/                    # Messagerie asynchrone
│   ├── Abstractions/           # Interfaces
│   │   ├── IEventBus.cs
│   │   ├── IIntegrationEventHandler.cs
│   │   └── IntegrationEvent.cs
│   ├── RabbitMQ/               # Implémentation RabbitMQ
│   │   ├── RabbitMQConnection.cs
│   │   └── RabbitMQEventBus.cs
│   └── Extensions/
│       └── ServiceCollectionExtensions.cs
│
└── Infrastructure/              # Infrastructure technique
    ├── Database/               # Accès aux données
    │   ├── BaseDbContext.cs    # DbContext avec audit
    │   ├── IUnitOfWork.cs
    │   └── Repository.cs       # Repository générique
    ├── Caching/                # Cache distribué
    │   ├── ICacheService.cs
    │   └── RedisCacheService.cs
    ├── Telemetry/              # Observabilité
    │   └── ActivityHelper.cs   # OpenTelemetry
    ├── HealthChecks/           # Santé des services
    │   ├── DatabaseHealthCheck.cs
    │   ├── RedisHealthCheck.cs
    │   ├── RabbitMQHealthCheck.cs
    │   └── HealthCheckExtensions.cs
    └── Extensions/
        └── ServiceCollectionExtensions.cs
```

## Principes architecturaux

### 1. Domain-Driven Design (DDD)

#### Entités (Entities)
- **BaseEntity** : Identité, audit automatique, soft delete, concurrence optimiste
- **AggregateRoot** : Point d'entrée de l'agrégat, gestion des événements de domaine
- Encapsulation forte avec setters privés
- Méthodes métier dans les entités

#### Value Objects
- Immuables par conception
- Égalité basée sur les valeurs
- Validation dans le constructeur
- Exemple : Email, Address, Money

#### Domain Events
- Capture des changements d'état significatifs
- Publication après persistance réussie
- Découplage entre agrégats

### 2. Clean Architecture

#### Couches
1. **Domain** : Entités, Value Objects, Domain Events
2. **Application** : Use Cases, Services, DTOs
3. **Infrastructure** : DbContext, Repositories, External Services
4. **API** : Controllers, Middlewares

#### Dépendances
- Infrastructure dépend de Domain
- Application dépend de Domain
- API dépend de Application et Infrastructure
- Domain ne dépend de rien (centre de l'architecture)

### 3. Pattern Result

Gestion des erreurs sans exceptions pour le flux métier :

```csharp
public Result<User> CreateUser(string email)
{
    if (!email.IsValidEmail())
        return Result<User>.Failure("INVALID_EMAIL", "Email is invalid");

    var user = new User(email);
    return Result<User>.Success(user);
}
```

Avantages :
- Erreurs explicites dans la signature
- Pas de try/catch pour le flux métier
- Composition fonctionnelle (Map, Bind)
- Performance (pas d'exceptions)

### 4. Repository Pattern

Abstraction de l'accès aux données :

```csharp
public interface IRepository<TEntity>
{
    Task<TEntity?> GetByIdAsync(Guid id);
    Task<TEntity> AddAsync(TEntity entity);
    void Update(TEntity entity);
    void Remove(TEntity entity);
    IQueryable<TEntity> AsQueryable();
}
```

Avantages :
- Testabilité (mocking facile)
- Changement de source de données
- Cohérence des opérations

### 5. Unit of Work

Gestion transactionnelle :

```csharp
await _unitOfWork.BeginTransactionAsync();
try
{
    // Opérations métier
    await _unitOfWork.CommitTransactionAsync();
}
catch
{
    await _unitOfWork.RollbackTransactionAsync();
    throw;
}
```

### 6. Event-Driven Architecture

#### Domain Events (intra-service)
- Communication au sein du même bounded context
- Synchrones (avant SaveChanges)
- Cohérence forte

#### Integration Events (inter-services)
- Communication entre bounded contexts
- Asynchrones (RabbitMQ)
- Cohérence éventuelle

```
[Service A] --Domain Event--> [Domain Handler]
     |
     +--Integration Event--> [RabbitMQ] --> [Service B]
```

## Patterns et pratiques

### 1. CQRS (Command Query Responsibility Segregation)

Séparation lecture/écriture :

```csharp
// Command (écriture)
public async Task<Result> CreateUserAsync(CreateUserCommand command)
{
    var user = new User(command.Email);
    await _repository.AddAsync(user);
    await _unitOfWork.SaveChangesAsync();
    return Result.Success();
}

// Query (lecture)
public async Task<UserDto> GetUserAsync(Guid id)
{
    return await _cache.GetOrCreateAsync(
        key: $"user:{id}",
        factory: () => _repository.GetByIdAsync(id));
}
```

### 2. Guard Clauses

Validation défensive :

```csharp
public User(Email email, string name)
{
    Email = Guard.AgainstNull(email, nameof(email));
    Name = Guard.AgainstNullOrEmpty(name, nameof(name));
}
```

### 3. Extension Methods

Code expressif et réutilisable :

```csharp
var slug = "Hello World!".ToSlug();
var isValid = email.IsValidEmail();
var relative = date.ToRelativeTime();
```

### 4. Options Pattern

Configuration typée :

```csharp
public class RabbitMQEventBusOptions
{
    public string ExchangeName { get; set; }
    public string QueueName { get; set; }
    public ushort PrefetchCount { get; set; }
}

services.Configure<RabbitMQEventBusOptions>(
    configuration.GetSection("RabbitMQ"));
```

### 5. Dependency Injection

Inversion de contrôle :

```csharp
services.AddScoped<IRepository<User>, Repository<User>>();
services.AddSingleton<ICacheService, RedisCacheService>();
services.AddSingleton<IEventBus, RabbitMQEventBus>();
```

## Observabilité

### 1. OpenTelemetry (Distributed Tracing)

Traçage distribué automatique :

```csharp
await ActivityHelper.ExecuteInActivityAsync(
    "UserService.CreateUser",
    async () =>
    {
        ActivityHelper.AddTag("user.id", userId);
        // Opération métier
    });
```

### 2. Structured Logging

Logs structurés :

```csharp
_logger.LogInformation(
    "User {UserId} created with email {Email}",
    userId, email);
```

### 3. Health Checks

Monitoring de la santé :

```csharp
services.AddHealthChecks()
    .AddDatabaseHealthCheck<AppDbContext>()
    .AddRedisHealthCheck()
    .AddRabbitMQHealthCheck();
```

Endpoints :
- `/health` : Santé globale
- `/health/ready` : Prêt à recevoir du trafic

## Résilience

### 1. Retry Policy (Polly)

Tentatives automatiques :

```csharp
var policy = new ResiliencePipelineBuilder()
    .AddRetry(new RetryStrategyOptions
    {
        MaxRetryAttempts = 5,
        Delay = TimeSpan.FromSeconds(2),
        BackoffType = DelayBackoffType.Exponential
    })
    .Build();
```

### 2. Circuit Breaker

Protection contre les défaillances en cascade :

```csharp
var circuitBreaker = new ResiliencePipelineBuilder()
    .AddCircuitBreaker(new CircuitBreakerStrategyOptions
    {
        FailureRatio = 0.5,
        SamplingDuration = TimeSpan.FromSeconds(30),
        MinimumThroughput = 10,
        BreakDuration = TimeSpan.FromSeconds(30)
    })
    .Build();
```

### 3. Timeout

Limite de temps d'exécution :

```csharp
var timeout = new ResiliencePipelineBuilder()
    .AddTimeout(TimeSpan.FromSeconds(30))
    .Build();
```

## Performance

### 1. Caching Strategy

- **Cache-Aside** : Lecture avec GetOrCreateAsync
- **Write-Through** : Invalidation après écriture
- **TTL** : Expiration automatique (30 min par défaut)

### 2. Database Optimizations

- **Query Splitting** : Éviter les requêtes cartésiennes
- **No Tracking** : Lecture seule sans suivi des changements
- **Connection Pooling** : Réutilisation des connexions
- **Indexes** : Sur les colonnes fréquemment interrogées

### 3. Asynchronous Operations

Toutes les opérations I/O sont asynchrones :

```csharp
await _repository.GetByIdAsync(id);
await _cache.GetAsync<User>(key);
await _eventBus.PublishAsync(event);
```

## Sécurité

### 1. SQL Injection

Protection via EF Core paramétrisé :

```csharp
var users = await _context.Users
    .Where(u => u.Email == email) // Paramétrisé
    .ToListAsync();
```

### 2. Concurrency Control

Gestion de la concurrence optimiste :

```csharp
public byte[]? RowVersion { get; protected set; }
```

### 3. Soft Delete

Préservation des données :

```csharp
public bool IsDeleted { get; protected set; }
public DateTime? DeletedAt { get; protected set; }
```

### 4. Input Validation

Validation à tous les niveaux :

- **Guards** : Validation défensive
- **Value Objects** : Validation dans le constructeur
- **DTOs** : Validation avec FluentValidation

## Testing

### 1. Unit Tests

Tests isolés des entités et value objects :

```csharp
[Fact]
public void User_UpdateEmail_ShouldAddDomainEvent()
{
    var user = new User(new Email("old@test.com"), "Test");
    user.UpdateEmail(new Email("new@test.com"));

    Assert.Single(user.DomainEvents);
    Assert.IsType<UserEmailChangedDomainEvent>(user.DomainEvents.First());
}
```

### 2. Integration Tests

Tests avec base de données en mémoire :

```csharp
[Fact]
public async Task CreateUser_ShouldPersistToDatabase()
{
    var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase("TestDb")
        .Options;

    using var context = new AppDbContext(options);
    var repository = new Repository<User>(context);

    var user = new User(new Email("test@test.com"), "Test");
    await repository.AddAsync(user);
    await context.SaveChangesAsync();

    var savedUser = await repository.GetByIdAsync(user.Id);
    Assert.NotNull(savedUser);
}
```

## Migration et déploiement

### 1. Database Migrations

EF Core Migrations :

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 2. Container Support

Docker :

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY . .
ENTRYPOINT ["dotnet", "YourService.dll"]
```

### 3. Kubernetes

Health checks pour liveness et readiness :

```yaml
livenessProbe:
  httpGet:
    path: /health
    port: 8080
readinessProbe:
  httpGet:
    path: /health/ready
    port: 8080
```

## Versions des packages

- **.NET** : 8.0
- **C#** : 12
- **Entity Framework Core** : 8.0.4
- **RabbitMQ.Client** : 6.8.1
- **StackExchange.Redis** : 2.7.33
- **Polly** : 8.3.1
- **OpenTelemetry** : 1.8.0

## Best Practices résumées

1. Utiliser le pattern Result pour les opérations métier
2. Valider avec Guards dans les constructeurs
3. Implémenter les événements de domaine dans les agrégats
4. Cacher les données fréquemment lues
5. Tracer les opérations critiques avec OpenTelemetry
6. Publier des événements d'intégration après commit
7. Utiliser les soft deletes par défaut
8. Gérer les transactions explicitement avec UnitOfWork
9. Toujours utiliser async/await pour les opérations I/O
10. Implémenter des health checks pour tous les services externes
