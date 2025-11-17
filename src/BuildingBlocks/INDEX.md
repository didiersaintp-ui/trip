# Index des BuildingBlocks MaaS

## Navigation rapide

### 📖 Documentation

| Fichier | Description | Niveau |
|---------|-------------|--------|
| [QUICKSTART.md](QUICKSTART.md) | Guide de démarrage rapide (5 min) | Débutant |
| [README.md](README.md) | Documentation complète de référence | Intermédiaire |
| [EXAMPLES.md](EXAMPLES.md) | Exemples complets et détaillés | Intermédiaire |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Principes architecturaux en profondeur | Avancé |
| [SUMMARY.txt](SUMMARY.txt) | Résumé visuel du projet | Tous |

### 📂 Projets

| Projet | Path | Description |
|--------|------|-------------|
| **Common** | `/src/BuildingBlocks/Common/` | Bibliothèque de base (Entities, Exceptions, Extensions, Guards, Results) |
| **EventBus** | `/src/BuildingBlocks/EventBus/` | Messagerie asynchrone avec RabbitMQ |
| **Infrastructure** | `/src/BuildingBlocks/Infrastructure/` | Infrastructure technique (Database, Cache, Telemetry, HealthChecks) |

## Par cas d'usage

### Je veux créer une nouvelle entité
→ Voir [Common/Entities/](Common/Entities/)
- `BaseEntity.cs` pour une entité simple
- `AggregateRoot.cs` pour une racine d'agrégat avec événements
- `ValueObject.cs` pour un objet de valeur

→ Exemple dans [EXAMPLES.md#entité-ddd](EXAMPLES.md)

### Je veux valider des données
→ Voir [Common/Guards/Guard.cs](Common/Guards/Guard.cs)

Exemples :
```csharp
Guard.AgainstNull(user, nameof(user));
Guard.AgainstNullOrEmpty(email, nameof(email));
Guard.AgainstInvalidEmail(email);
```

### Je veux gérer des erreurs sans exceptions
→ Voir [Common/Results/](Common/Results/)
- `Result.cs` pour opérations sans retour
- `ResultT.cs` pour opérations avec retour

→ Exemple dans [EXAMPLES.md#service-avec-result-pattern](EXAMPLES.md)

### Je veux communiquer entre microservices
→ Voir [EventBus/](EventBus/)
- Créer un événement héritant de `IntegrationEvent`
- Créer un handler implémentant `IIntegrationEventHandler<T>`
- Publier avec `IEventBus.PublishAsync()`

→ Exemple dans [EXAMPLES.md#événements-dintégration](EXAMPLES.md)

### Je veux accéder à la base de données
→ Voir [Infrastructure/Database/](Infrastructure/Database/)
- `BaseDbContext.cs` pour votre DbContext
- `Repository.cs` pour le repository pattern
- `IUnitOfWork.cs` pour les transactions

→ Exemple dans [EXAMPLES.md#repository-pattern](EXAMPLES.md)

### Je veux utiliser le cache
→ Voir [Infrastructure/Caching/](Infrastructure/Caching/)
- `ICacheService.cs` pour l'interface
- `RedisCacheService.cs` pour l'implémentation

→ Exemple dans [EXAMPLES.md#cache](EXAMPLES.md)

### Je veux tracer mes opérations
→ Voir [Infrastructure/Telemetry/ActivityHelper.cs](Infrastructure/Telemetry/ActivityHelper.cs)

→ Exemple dans [EXAMPLES.md#opentelemetry](EXAMPLES.md)

### Je veux ajouter des health checks
→ Voir [Infrastructure/HealthChecks/](Infrastructure/HealthChecks/)
- `DatabaseHealthCheck.cs`
- `RedisHealthCheck.cs`
- `RabbitMQHealthCheck.cs`

## Par composant technique

### Entities & Value Objects (DDD)
- [BaseEntity.cs](Common/Entities/BaseEntity.cs) - Entité avec ID, audit, soft delete
- [AggregateRoot.cs](Common/Entities/AggregateRoot.cs) - Racine d'agrégat avec événements de domaine
- [ValueObject.cs](Common/Entities/ValueObject.cs) - Objet de valeur immutable

### Exceptions
- [DomainException.cs](Common/Exceptions/DomainException.cs) - Exception de base
- [NotFoundException.cs](Common/Exceptions/NotFoundException.cs) - Entité non trouvée
- [ValidationException.cs](Common/Exceptions/ValidationException.cs) - Erreur de validation
- [BusinessRuleException.cs](Common/Exceptions/BusinessRuleException.cs) - Règle métier violée
- [ConflictException.cs](Common/Exceptions/ConflictException.cs) - Conflit d'état
- [UnauthorizedException.cs](Common/Exceptions/UnauthorizedException.cs) - Accès non autorisé

### Extensions utilitaires
- [StringExtensions.cs](Common/Extensions/StringExtensions.cs) - 20+ méthodes pour chaînes
  - `ToSlug()`, `Mask()`, `IsValidEmail()`, `ToCamelCase()`, etc.
- [DateTimeExtensions.cs](Common/Extensions/DateTimeExtensions.cs) - 25+ méthodes pour dates
  - `StartOfDay()`, `ToRelativeTime()`, `AddBusinessDays()`, etc.

### Guards (Validation défensive)
- [Guard.cs](Common/Guards/Guard.cs) - 15+ méthodes de validation
  - `AgainstNull()`, `AgainstNullOrEmpty()`, `AgainstNegative()`, etc.

### Pattern Result
- [Result.cs](Common/Results/Result.cs) - Résultat sans valeur
- [ResultT.cs](Common/Results/ResultT.cs) - Résultat avec valeur générique

### Event Bus (RabbitMQ)
- [IntegrationEvent.cs](EventBus/Abstractions/IntegrationEvent.cs) - Base événement
- [IIntegrationEventHandler.cs](EventBus/Abstractions/IIntegrationEventHandler.cs) - Interface handler
- [IEventBus.cs](EventBus/Abstractions/IEventBus.cs) - Interface event bus
- [RabbitMQEventBus.cs](EventBus/RabbitMQ/RabbitMQEventBus.cs) - Implémentation RabbitMQ
- [RabbitMQConnection.cs](EventBus/RabbitMQ/RabbitMQConnection.cs) - Connexion persistante

### Database (PostgreSQL + EF Core)
- [BaseDbContext.cs](Infrastructure/Database/BaseDbContext.cs) - DbContext avec audit auto
- [IUnitOfWork.cs](Infrastructure/Database/IUnitOfWork.cs) - Interface Unit of Work
- [Repository.cs](Infrastructure/Database/Repository.cs) - Repository générique

### Cache (Redis)
- [ICacheService.cs](Infrastructure/Caching/ICacheService.cs) - Interface cache
- [RedisCacheService.cs](Infrastructure/Caching/RedisCacheService.cs) - Implémentation Redis

### Telemetry (OpenTelemetry)
- [ActivityHelper.cs](Infrastructure/Telemetry/ActivityHelper.cs) - Helpers pour traçage distribué

### Health Checks
- [DatabaseHealthCheck.cs](Infrastructure/HealthChecks/DatabaseHealthCheck.cs) - PostgreSQL
- [RedisHealthCheck.cs](Infrastructure/HealthChecks/RedisHealthCheck.cs) - Redis
- [RabbitMQHealthCheck.cs](Infrastructure/HealthChecks/RabbitMQHealthCheck.cs) - RabbitMQ
- [HealthCheckExtensions.cs](Infrastructure/HealthChecks/HealthCheckExtensions.cs) - Extensions

### Extensions DI
- [Common/Extensions](Common/Extensions/) - Extensions utilitaires
- [EventBus/Extensions/ServiceCollectionExtensions.cs](EventBus/Extensions/ServiceCollectionExtensions.cs) - DI EventBus
- [Infrastructure/Extensions/ServiceCollectionExtensions.cs](Infrastructure/Extensions/ServiceCollectionExtensions.cs) - DI Infrastructure

## Parcours d'apprentissage

### Niveau 1 : Débutant (1-2 heures)
1. Lire [QUICKSTART.md](QUICKSTART.md)
2. Créer votre premier microservice avec le template
3. Tester les endpoints de base
4. Consulter les health checks

### Niveau 2 : Intermédiaire (1 journée)
1. Lire [README.md](README.md) en détail
2. Étudier [EXAMPLES.md](EXAMPLES.md)
3. Implémenter un CRUD complet
4. Publier et consommer des événements
5. Utiliser le cache Redis

### Niveau 3 : Avancé (2-3 jours)
1. Lire [ARCHITECTURE.md](ARCHITECTURE.md)
2. Comprendre tous les patterns
3. Implémenter CQRS
4. Gérer les transactions complexes
5. Optimiser les performances
6. Mettre en place l'observabilité complète

## Ressources externes

### Documentation officielle
- [.NET 8](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-8)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)
- [RabbitMQ](https://www.rabbitmq.com/documentation.html)
- [Redis](https://redis.io/documentation)
- [OpenTelemetry](https://opentelemetry.io/docs/)

### Patterns et Architecture
- [Domain-Driven Design](https://martinfowler.com/tags/domain%20driven%20design.html)
- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [CQRS](https://martinfowler.com/bliki/CQRS.html)
- [Event-Driven Architecture](https://martinfowler.com/articles/201701-event-driven.html)

### Livres recommandés
- "Domain-Driven Design" par Eric Evans
- "Clean Architecture" par Robert C. Martin
- "Implementing Domain-Driven Design" par Vaughn Vernon
- "Building Microservices" par Sam Newman

## Support et contribution

### Questions fréquentes
Consultez les exemples dans [EXAMPLES.md](EXAMPLES.md) qui couvrent la plupart des cas d'usage.

### Signaler un problème
Les BuildingBlocks sont conçus pour être robustes, mais si vous trouvez un problème :
1. Vérifiez la documentation
2. Consultez les exemples
3. Vérifiez votre configuration

### Amélioration continue
Ces BuildingBlocks sont évolutifs. Pour ajouter des fonctionnalités :
1. Respecter les patterns existants
2. Maintenir la compatibilité
3. Documenter les changements
4. Ajouter des tests

## Changelog

### Version 1.0.0 (2025-11-16)
- ✅ Création initiale
- ✅ BuildingBlocks.Common complet
- ✅ BuildingBlocks.EventBus complet
- ✅ BuildingBlocks.Infrastructure complet
- ✅ Documentation complète
- ✅ Exemples détaillés

## Licence

Ces BuildingBlocks sont créés pour le projet MaaS (Mobility as a Service).

---

**Dernière mise à jour** : 2025-11-16
**Version** : 1.0.0
**Auteur** : Équipe MaaS
