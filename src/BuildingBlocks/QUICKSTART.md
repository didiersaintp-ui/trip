# Quick Start - BuildingBlocks MaaS

## Installation rapide

### 1. Ajouter les références aux projets

Dans votre microservice, ajoutez les références aux BuildingBlocks :

```xml
<ItemGroup>
  <ProjectReference Include="..\..\BuildingBlocks\Common\Common.csproj" />
  <ProjectReference Include="..\..\BuildingBlocks\EventBus\EventBus.csproj" />
  <ProjectReference Include="..\..\BuildingBlocks\Infrastructure\Infrastructure.csproj" />
</ItemGroup>
```

### 2. Configuration minimale (Program.cs)

```csharp
using BuildingBlocks.Infrastructure.Extensions;
using BuildingBlocks.EventBus.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure complète (Database + Cache + Health Checks)
builder.Services.AddInfrastructure<YourDbContext>(
    builder.Configuration,
    dbConnectionString: builder.Configuration.GetConnectionString("Database")!,
    redisConnectionString: builder.Configuration.GetConnectionString("Redis")!);

// Event Bus (RabbitMQ)
builder.Services.AddRabbitMQEventBus(
    builder.Configuration,
    connectionString: builder.Configuration.GetConnectionString("RabbitMQ")!);

// Vos services
builder.Services.AddScoped<YourService>();

var app = builder.Build();

// Health checks
app.MapHealthChecks("/health");

// Event Bus
var eventBus = app.Services.GetRequiredService<IEventBus>();
eventBus.StartConsuming();

app.Run();
```

### 3. Configuration (appsettings.json)

```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Database=maas_yourservice;Username=postgres;Password=postgres",
    "Redis": "localhost:6379",
    "RabbitMQ": "amqp://guest:guest@localhost:5672"
  },
  "RabbitMQ": {
    "ExchangeName": "maas_event_bus",
    "QueueName": "your-service",
    "PrefetchCount": 1,
    "RetryCount": 5
  }
}
```

## Exemples d'utilisation rapide

### Entité DDD

```csharp
using BuildingBlocks.Common.Entities;

public class Product : AggregateRoot
{
    public string Name { get; private set; }
    public decimal Price { get; private set; }

    private Product() { }

    public Product(string name, decimal price)
    {
        Id = Guid.NewGuid();
        Name = name;
        Price = price;
    }

    public void UpdatePrice(decimal newPrice)
    {
        Price = newPrice;
        MarkAsModified();
        AddDomainEvent(new ProductPriceChangedEvent(Id, newPrice));
    }
}
```

### Service avec Result Pattern

```csharp
using BuildingBlocks.Common.Results;
using BuildingBlocks.Infrastructure.Database;

public class ProductService
{
    private readonly IRepository<Product> _repository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<Result<Product>> CreateProductAsync(string name, decimal price)
    {
        if (price <= 0)
            return Result<Product>.Failure("INVALID_PRICE", "Price must be positive");

        var product = new Product(name, price);
        await _repository.AddAsync(product);
        await _unitOfWork.SaveChangesAsync();

        return Result<Product>.Success(product);
    }
}
```

### Controller avec Result

```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ProductService _service;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        var result = await _service.CreateProductAsync(dto.Name, dto.Price);

        return result.Match(
            onSuccess: product => Ok(product),
            onFailure: error => BadRequest(new { error = error.Message }));
    }
}
```

### Cache

```csharp
using BuildingBlocks.Infrastructure.Caching;

public class ProductService
{
    private readonly ICacheService _cache;

    public async Task<Product?> GetProductAsync(Guid id)
    {
        return await _cache.GetOrCreateAsync(
            $"product:{id}",
            async () => await _repository.GetByIdAsync(id),
            absoluteExpiration: TimeSpan.FromMinutes(30));
    }
}
```

### Événements d'intégration

```csharp
// 1. Définir l'événement
public record ProductCreatedEvent : IntegrationEvent
{
    public Guid ProductId { get; init; }
    public string Name { get; init; }
}

// 2. Publier l'événement
await _eventBus.PublishAsync(new ProductCreatedEvent
{
    ProductId = product.Id,
    Name = product.Name
});

// 3. Créer un handler
public class ProductCreatedEventHandler
    : IIntegrationEventHandler<ProductCreatedEvent>
{
    public async Task HandleAsync(ProductCreatedEvent @event, CancellationToken ct)
    {
        // Traiter l'événement
    }
}

// 4. S'abonner
services.SubscribeToIntegrationEvent<ProductCreatedEvent, ProductCreatedEventHandler>();
```

### OpenTelemetry

```csharp
using BuildingBlocks.Infrastructure.Telemetry;

public async Task<Product> CreateProductAsync(string name, decimal price)
{
    return await ActivityHelper.ExecuteInActivityAsync(
        "ProductService.CreateProduct",
        async () =>
        {
            ActivityHelper.AddTags(
                ("product.name", name),
                ("product.price", price));

            var product = new Product(name, price);
            await _repository.AddAsync(product);
            await _unitOfWork.SaveChangesAsync();

            return product;
        });
}
```

## Commandes Docker pour les dépendances

### PostgreSQL

```bash
docker run -d \
  --name postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=maas \
  -p 5432:5432 \
  postgres:16-alpine
```

### Redis

```bash
docker run -d \
  --name redis \
  -p 6379:6379 \
  redis:7-alpine
```

### RabbitMQ

```bash
docker run -d \
  --name rabbitmq \
  -p 5672:5672 \
  -p 15672:15672 \
  rabbitmq:3-management-alpine
```

### Docker Compose (tout en un)

```yaml
version: '3.8'

services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: maas
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data

  rabbitmq:
    image: rabbitmq:3-management-alpine
    ports:
      - "5672:5672"
      - "15672:15672"
    environment:
      RABBITMQ_DEFAULT_USER: guest
      RABBITMQ_DEFAULT_PASS: guest
    volumes:
      - rabbitmq_data:/var/lib/rabbitmq

volumes:
  postgres_data:
  redis_data:
  rabbitmq_data:
```

Démarrer :
```bash
docker-compose up -d
```

## Endpoints utiles

- **API** : http://localhost:5000
- **Health Check** : http://localhost:5000/health
- **Ready Check** : http://localhost:5000/health/ready
- **RabbitMQ Management** : http://localhost:15672 (guest/guest)

## Prochaines étapes

1. Lire [README.md](README.md) pour la documentation complète
2. Consulter [EXAMPLES.md](EXAMPLES.md) pour des exemples détaillés
3. Étudier [ARCHITECTURE.md](ARCHITECTURE.md) pour comprendre les principes
4. Implémenter votre premier microservice avec ces BuildingBlocks

## Support

Pour toute question ou problème :
1. Consultez la documentation dans les fichiers .md
2. Vérifiez les exemples dans EXAMPLES.md
3. Examinez le code source des BuildingBlocks

## Checklist de démarrage

- [ ] PostgreSQL installé et accessible
- [ ] Redis installé et accessible
- [ ] RabbitMQ installé et accessible
- [ ] Références aux BuildingBlocks ajoutées
- [ ] Configuration dans appsettings.json
- [ ] DbContext créé héritant de BaseDbContext
- [ ] Services enregistrés dans Program.cs
- [ ] Health checks configurés
- [ ] Event Bus démarré
- [ ] Premier endpoint testé

Bon développement avec les BuildingBlocks MaaS! 🚀
