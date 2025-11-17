# RealtimeService - Architecture

## Vue d'ensemble

RealtimeService est un microservice de gestion des données temps réel pour les transports en commun. Il supporte les formats GTFS-Realtime et SIRI, et fournit des API REST et WebSocket pour la consommation des données.

## Architecture en couches (Clean Architecture)

```
┌─────────────────────────────────────────────────────────────┐
│                     RealtimeService.API                      │
│  ┌───────────────┐  ┌──────────────┐  ┌─────────────────┐  │
│  │  Controllers  │  │  SignalR Hub │  │  Health Checks  │  │
│  └───────────────┘  └──────────────┘  └─────────────────┘  │
└─────────────────────────────────────────────────────────────┘
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                 RealtimeService.Application                  │
│  ┌───────────┐  ┌──────────┐  ┌──────────┐  ┌───────────┐ │
│  │  Queries  │  │  Handlers│  │   DTOs   │  │  Mappers  │ │
│  └───────────┘  └──────────┘  └──────────┘  └───────────┘ │
└─────────────────────────────────────────────────────────────┘
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                  RealtimeService.Domain                      │
│  ┌──────────┐  ┌──────────────┐  ┌────────────────────┐   │
│  │ Entities │  │ ValueObjects │  │  IRealtimeRepo     │   │
│  └──────────┘  └──────────────┘  └────────────────────┘   │
└─────────────────────────────────────────────────────────────┘
                            ▼
┌─────────────────────────────────────────────────────────────┐
│               RealtimeService.Infrastructure                 │
│  ┌──────────┐  ┌───────┐  ┌────────────┐  ┌─────────────┐ │
│  │ DbContext│  │ Redis │  │  Parsers   │  │  Consumers  │ │
│  └──────────┘  └───────┘  └────────────┘  └─────────────┘ │
│  ┌──────────────────────────────────────────────────────┐  │
│  │         Background Polling Services                   │  │
│  └──────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

## Flux de données

### 1. Ingestion des données (Background Services)

```
External Feed         Parser              Redis           SignalR Hub
    (GTFS-RT/SIRI)       │                  │                 │
         │               │                  │                 │
         │  HTTP GET     │                  │                 │
         │◄──────────────│                  │                 │
         │               │                  │                 │
         │  Feed Data    │                  │                 │
         ├──────────────►│                  │                 │
         │               │  Parse           │                 │
         │               ├─────────►        │                 │
         │               │  Domain Entities │                 │
         │               │                  │                 │
         │               │  Save (TTL)      │                 │
         │               ├─────────────────►│                 │
         │               │                  │  Notify         │
         │               │                  ├────────────────►│
         │               │                  │  Broadcast      │
```

### 2. Consommation des données (API)

```
Client App          REST API         MediatR          Repository        Redis
    │                  │                │                 │               │
    │  GET /trip-updates                │                 │               │
    ├─────────────────►│                │                 │               │
    │                  │  Query         │                 │               │
    │                  ├───────────────►│                 │               │
    │                  │                │  GetTripUpdates │               │
    │                  │                ├────────────────►│               │
    │                  │                │                 │  GET data     │
    │                  │                │                 ├──────────────►│
    │                  │                │                 │  Domain Entities
    │                  │                │                 │◄──────────────┤
    │                  │                │  Entities       │               │
    │                  │                │◄────────────────┤               │
    │                  │  DTOs          │                 │               │
    │                  │◄───────────────┤                 │               │
    │  JSON Response   │                │                 │               │
    │◄─────────────────┤                │                 │               │
```

### 3. Streaming temps réel (SignalR)

```
Client App       SignalR Hub      Background Service      Redis
    │                │                    │                  │
    │  Connect       │                    │                  │
    ├───────────────►│                    │                  │
    │                │                    │                  │
    │  Subscribe to  │                    │                  │
    │  Route 123     │                    │                  │
    ├───────────────►│                    │                  │
    │                │  Add to Group      │                  │
    │                │  "route_123"       │                  │
    │                │                    │                  │
    │                │                    │  New Data        │
    │                │                    │◄─────────────────┤
    │                │  Notify Group      │                  │
    │                │◄───────────────────┤                  │
    │  Real-time     │                    │                  │
    │  Update        │                    │                  │
    │◄───────────────┤                    │                  │
```

## Composants clés

### 1. Domain Layer

#### Entities
- **TripUpdate**: Mises à jour de voyages avec retards/avances
- **VehiclePosition**: Position GPS et état des véhicules
- **Alert**: Alertes de service (perturbations, travaux)
- **StopTimeUpdate**: Mise à jour d'arrêt spécifique
- **Position**: Coordonnées géographiques

#### ValueObjects
- **Delay**: Représentation du retard avec méthodes utilitaires

#### Repositories
- **IRealtimeRepository**: Interface pour accès aux données

### 2. Application Layer

#### Queries (CQRS)
- GetTripUpdatesQuery
- GetVehiclePositionsQuery
- GetAlertsQuery

#### Handlers
- Implémentent la logique métier
- Utilisent MediatR pour découplage
- Mappent les entités vers DTOs

#### DTOs
- Objets de transfert pour API
- Incluent des informations dérivées (ex: delay description)

### 3. Infrastructure Layer

#### Parsers
- **GtfsRtParser**: Parse Protocol Buffer GTFS-RT
- **SiriParser**: Parse XML SIRI

#### Consumers
- **GtfsRtConsumerService**: Fetch et traitement GTFS-RT
- **SiriConsumerService**: Fetch et traitement SIRI
- Retry policies avec Polly

#### Storage
- **RealtimeRedisService**: Stockage ultra-rapide avec TTL
- **RealtimeDbContext**: Persistance optionnelle (archivage)
- **RealtimeRepository**: Implémentation IRealtimeRepository

#### Background Services
- **GtfsRtPollingService**: Polling automatique GTFS-RT (30s)
- **SiriPollingService**: Polling automatique SIRI (60s)

### 4. API Layer

#### Controllers
- **RealtimeController**: Endpoints REST pour queries

#### SignalR Hub
- **RealtimeHub**: WebSocket pour streaming temps réel
- Groupes pour filtrage (route, vehicle, area)

## Modèles de données

### GTFS-Realtime

```
FeedMessage
└── Entity[]
    ├── TripUpdate
    │   ├── Trip (id, route, direction)
    │   ├── Vehicle
    │   └── StopTimeUpdate[]
    │       ├── StopSequence
    │       ├── Arrival (delay, time)
    │       └── Departure (delay, time)
    │
    ├── VehiclePosition
    │   ├── Vehicle (id, label)
    │   ├── Trip
    │   ├── Position (lat, lon, bearing, speed)
    │   ├── CurrentStop
    │   └── OccupancyStatus
    │
    └── Alert
        ├── Cause & Effect
        ├── Severity
        ├── HeaderText[]
        ├── DescriptionText[]
        ├── ActivePeriod[]
        └── InformedEntity[]
```

### SIRI

```
Siri
├── EstimatedTimetable
│   └── EstimatedVehicleJourney[]
│       ├── LineRef, DirectionRef
│       ├── VehicleRef
│       └── EstimatedCall[]
│           ├── StopPointRef
│           ├── AimedArrivalTime
│           └── ExpectedArrivalTime
│
├── VehicleMonitoring
│   └── VehicleActivity[]
│       └── MonitoredVehicleJourney
│           ├── LineRef
│           ├── VehicleRef
│           ├── VehicleLocation
│           └── Bearing
│
└── SituationExchange
    └── PtSituationElement[]
        ├── SituationNumber
        ├── Summary
        ├── Description
        ├── Severity
        ├── ValidityPeriod
        └── Affects (Lines, Stops)
```

## Stratégies de stockage

### Redis (Primary Storage)
- **Keys**: `rt:trip:{tripId}`, `rt:vehicle:{vehicleId}`, `rt:alert:{alertId}`
- **Sets**: `rt:route_trips:{routeId}`, `rt:all_vehicles`, etc.
- **TTL**: 30-90 secondes selon le type
- **Format**: JSON sérialisé

### PostgreSQL (Optional Archive)
- Tables pour TripUpdates, VehiclePositions, Alerts
- Owned entities pour nested objects
- Indexation sur IDs, routes, timestamp

## Patterns et principes

### Architecture
- ✅ Clean Architecture / Onion Architecture
- ✅ Domain-Driven Design (DDD)
- ✅ CQRS (Command Query Responsibility Segregation)
- ✅ Repository Pattern
- ✅ Dependency Injection

### Resilience
- ✅ Retry avec backoff exponentiel (Polly)
- ✅ Circuit Breaker pattern
- ✅ Health checks
- ✅ Graceful degradation

### Performance
- ✅ Redis pour ultra-faible latence
- ✅ Batch operations
- ✅ Parallel processing
- ✅ TTL automatique
- ✅ Connection pooling

## Considérations de scalabilité

### Horizontal Scaling
- Stateless API (peut être répliqué)
- SignalR avec Redis backplane pour multi-instances
- Background services avec distributed locks

### Vertical Scaling
- Redis memory optimisation
- Batch size configuration
- Polling interval tuning

### Monitoring
- Health checks endpoints
- Structured logging
- Metrics sur fetch/parse/store times
- Redis memory metrics

## Sécurité

### API Security
- CORS configuration
- Rate limiting (à implémenter)
- API keys pour feeds externes
- HTTPS en production

### Data Privacy
- Pas de données personnelles
- Données publiques uniquement
- TTL court pour privacy

## Déploiement

### Container Strategy
- Multi-stage Docker build
- Alpine base pour size
- Health checks dans container

### Environment Variables
- Configuration via env vars
- Secrets management
- Different configs per environment

## Intégrations futures possibles

1. **Message Queue**: RabbitMQ/Kafka pour event sourcing
2. **Cache Layer**: L2 cache avec MemoryCache
3. **Analytics**: Export vers data warehouse
4. **Machine Learning**: Prédictions de retards
5. **Multi-tenant**: Support de plusieurs agences
6. **GraphQL**: En plus de REST
7. **gRPC**: Pour communication inter-services

## Références

- [GTFS-Realtime Reference](https://gtfs.org/realtime/reference/)
- [SIRI Standard](https://www.transmodel-cen.eu/siri-standard/)
- [SignalR Documentation](https://docs.microsoft.com/aspnet/core/signalr/)
- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
