# RealtimeService

Microservice de gestion des données temps réel pour les transports en commun (GTFS-RT et SIRI).

## Architecture

### Couches

1. **Domain** - Entités métier, ValueObjects, et interfaces de repository
2. **Application** - Logique applicative, queries, DTOs, et mappers
3. **Infrastructure** - Implémentation de la persistance, parsers, et services externes
4. **API** - Points d'entrée REST et SignalR pour les clients

### Technologies

- **.NET 8** - Framework principal
- **Redis** - Stockage ultra-rapide des données temps réel (TTL automatique)
- **PostgreSQL** - Base de données pour archivage (optionnel)
- **SignalR** - WebSocket pour streaming temps réel
- **MediatR** - Pattern CQRS
- **AutoMapper** - Mapping objet-objet
- **Polly** - Résilience et retry policies
- **Google.Protobuf** - Parser GTFS-RT Protocol Buffers
- **Entity Framework Core** - ORM pour PostgreSQL

## Fonctionnalités

### Données temps réel supportées

1. **TripUpdates** (Mises à jour de voyages)
   - Retards/avances des trains/bus
   - Modifications d'horaires
   - Annulations de services

2. **VehiclePositions** (Positions des véhicules)
   - Localisation GPS en temps réel
   - État du véhicule (en mouvement, à l'arrêt)
   - Taux d'occupation

3. **Alerts** (Alertes de service)
   - Perturbations
   - Travaux
   - Incidents

### Sources de données

- **GTFS-Realtime** - Format Protocol Buffer standard
- **SIRI** - Format XML utilisé en Europe (IDFM, etc.)

### Polling automatique

- Services de polling en arrière-plan
- Intervalle configurable (30-60s)
- Retry automatique avec backoff exponentiel
- Stratégie de failover

## API Endpoints

### REST API

```
GET /api/realtime/trip-updates
GET /api/realtime/trip-updates/{tripId}
GET /api/realtime/vehicle-positions
GET /api/realtime/vehicle-positions/{vehicleId}
GET /api/realtime/alerts
GET /api/realtime/alerts/{alertId}
GET /health
```

### SignalR Hub

**Endpoint:** `/hubs/realtime`

**Méthodes:**
- `SubscribeToRoute(routeId)` - S'abonner aux updates d'une ligne
- `SubscribeToVehicle(vehicleId)` - S'abonner aux updates d'un véhicule
- `SubscribeToArea(minLat, minLon, maxLat, maxLon)` - S'abonner aux updates d'une zone
- `SubscribeToAll()` - S'abonner à tous les updates (attention: volume élevé)

**Events reçus:**
- `InitialData` - Données initiales lors de la souscription
- `TripUpdate` - Mise à jour d'un voyage
- `VehiclePositionUpdate` - Mise à jour de position
- `AlertUpdate` - Nouvelle alerte

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:6379",
    "RealtimeDb": "Host=localhost;Database=realtime_db;Username=postgres;Password=postgres"
  },
  "GtfsRealtime": {
    "EnablePolling": true,
    "PollingIntervalSeconds": 30,
    "Feeds": [
      {
        "Url": "https://api.example.com/gtfs-rt/trip-updates",
        "Type": "TripUpdates",
        "ApiKey": "your-api-key"
      }
    ]
  },
  "Siri": {
    "EnablePolling": true,
    "PollingIntervalSeconds": 60,
    "Feeds": [
      {
        "Url": "https://api.example.com/siri/estimated-timetable",
        "Type": "EstimatedTimetable",
        "ApiKey": "your-api-key"
      }
    ]
  }
}
```

### Variables d'environnement

```bash
ASPNETCORE_ENVIRONMENT=Development|Production
ConnectionStrings__Redis=redis:6379
ConnectionStrings__RealtimeDb=Host=postgres;Database=realtime_db;...
GtfsRealtime__EnablePolling=true
GtfsRealtime__PollingIntervalSeconds=30
Siri__EnablePolling=true
```

## Déploiement

### Docker

```bash
# Build
docker build -t realtime-service -f Dockerfile ../../..

# Run
docker run -p 8080:8080 \
  -e ConnectionStrings__Redis=redis:6379 \
  realtime-service
```

### Docker Compose

```yaml
services:
  realtime-service:
    build:
      context: ../../..
      dockerfile: src/Services/RealtimeService/Dockerfile
    ports:
      - "8080:8080"
    environment:
      - ConnectionStrings__Redis=redis:6379
      - GtfsRealtime__EnablePolling=true
    depends_on:
      - redis

  redis:
    image: redis:7-alpine
    ports:
      - "6379:6379"
    volumes:
      - redis-data:/data

volumes:
  redis-data:
```

## Développement

### Prérequis

- .NET 8 SDK
- Redis
- PostgreSQL (optionnel)

### Lancer en local

```bash
# Démarrer Redis
docker run -d -p 6379:6379 redis:7-alpine

# Restaurer les dépendances
cd src/Services/RealtimeService/RealtimeService.API
dotnet restore

# Lancer l'application
dotnet run
```

L'API sera disponible sur `http://localhost:5000`
Swagger UI: `http://localhost:5000/swagger`
SignalR Hub: `ws://localhost:5000/hubs/realtime`

## Monitoring

### Health Checks

```bash
curl http://localhost:8080/health
```

### Métriques

Les logs incluent:
- Temps de fetch des feeds
- Nombre d'entités traitées
- Erreurs de parsing
- Performance Redis

## Performances

- **Redis TTL**: Expiration automatique des données périmées
- **Batch operations**: Écriture groupée dans Redis
- **Parallel processing**: Fetch parallèle de plusieurs feeds
- **Connection pooling**: Redis connection multiplexer
- **Retry policies**: Polly pour la résilience

## Limites et considérations

1. **Volume de données**: Le hub SignalR peut générer un trafic important
2. **Redis memory**: Surveiller l'utilisation mémoire de Redis
3. **API rate limits**: Respecter les limites des fournisseurs GTFS-RT/SIRI
4. **Network latency**: Le polling peut être affecté par la latence réseau

## Support GTFS-RT

Entités supportées:
- ✅ TripUpdate
- ✅ VehiclePosition
- ✅ Alert
- ✅ StopTimeUpdate
- ✅ Position
- ✅ TranslatedString

## Support SIRI

Modules supportés:
- ✅ EstimatedTimetable (SM)
- ✅ VehicleMonitoring (VM)
- ✅ GeneralMessage (GM)
- ✅ SituationExchange (SX)
- ⚠️ StopMonitoring (SM) - Partiel

## Licence

Propriétaire - Tous droits réservés
