# DataIngestor Service

Microservice pour l'ingestion et la gestion des données de transport public au format GTFS, GTFS-RT et NeTEx.

## Architecture

Le service suit une architecture Clean Architecture en couches :

### DataIngestor.Domain
- **Entities** : Entités métier (GtfsFeed, Network, Agency, Route, Stop, Trip, StopTime)
- **Value Objects** : Objets valeur (GeoLocation)
- **Enums** : Énumérations (FeedStatus, RouteType, LocationType)
- **Repositories** : Interfaces de repositories
- **Services** : Interfaces de services métier

### DataIngestor.Application
- **Commands** : Commandes CQRS (CreateGtfsFeed, UpdateGtfsFeed, ImportGtfsFeed, etc.)
- **Queries** : Requêtes CQRS (GetAllGtfsFeeds, GetGtfsFeedById, etc.)
- **Handlers** : Gestionnaires de commandes et requêtes
- **DTOs** : Objets de transfert de données
- **Validators** : Validateurs FluentValidation

### DataIngestor.Infrastructure
- **Persistence** : DbContext EF Core et configurations
- **Repositories** : Implémentations des repositories
- **Services** :
  - `GtfsParserService` : Parser complet pour fichiers GTFS
  - `GtfsDownloaderService` : Téléchargement avec retry policy
  - `NetexParserService` : Parser NeTEx (stub)
- **BackgroundJobs** : Job Quartz pour synchronisation quotidienne

### DataIngestor.API
- **Controllers** : API REST (GtfsFeeds, Health)
- **Configuration** : OpenTelemetry, Health Checks, Swagger, Serilog

## Fonctionnalités

### Gestion des feeds GTFS
- Création et gestion de sources de données GTFS
- Import automatique ou manuel
- Validation des fichiers GTFS
- Gestion des erreurs avec retry
- Synchronisation quotidienne automatique

### Intégration transport.data.gouv.fr
- Découverte automatique des feeds disponibles
- Téléchargement avec gestion des erreurs
- Support de l'API REST transport.data.gouv.fr

### Parsing GTFS
- Support complet de la spécification GTFS
- Fichiers supportés :
  - agency.txt (agences)
  - stops.txt (arrêts avec géolocalisation)
  - routes.txt (lignes)
  - trips.txt (voyages)
  - stop_times.txt (horaires)

### Base de données
- PostgreSQL avec PostGIS pour les données géospatiales
- Migrations EF Core
- Index optimisés pour les requêtes
- Support des transactions

### Observabilité
- Logs structurés avec Serilog
- Métriques et traces avec OpenTelemetry
- Health checks (liveness, readiness)
- Swagger/OpenAPI

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DataIngestorDb": "Host=localhost;Port=5432;Database=maas_data_ingestor;Username=postgres;Password=postgres"
  },
  "OpenTelemetry": {
    "Endpoint": "http://localhost:4317"
  },
  "RunMigrations": false
}
```

### Variables d'environnement

- `ASPNETCORE_ENVIRONMENT` : Environnement (Development, Production)
- `ConnectionStrings__DataIngestorDb` : Chaîne de connexion PostgreSQL
- `OpenTelemetry__Endpoint` : Endpoint OTLP pour télémétrie
- `RunMigrations` : Exécuter les migrations au démarrage (true/false)

## Démarrage

### Prérequis

- .NET 8.0 SDK
- PostgreSQL 14+ avec extension PostGIS
- (Optionnel) Docker

### Local

```bash
# Restaurer les dépendances
dotnet restore

# Créer la base de données
dotnet ef database update --project src/Services/DataIngestor/DataIngestor.Infrastructure --startup-project src/Services/DataIngestor/DataIngestor.API

# Lancer l'API
dotnet run --project src/Services/DataIngestor/DataIngestor.API
```

L'API sera accessible sur : http://localhost:5100

### Docker

```bash
# Build
docker build -f src/Services/DataIngestor/Dockerfile -t data-ingestor:latest .

# Run
docker run -p 8080:8080 \
  -e ConnectionStrings__DataIngestorDb="Host=host.docker.internal;Port=5432;Database=maas_data_ingestor;Username=postgres;Password=postgres" \
  data-ingestor:latest
```

## API Endpoints

### GTFS Feeds

- `GET /api/gtfsfeeds` - Liste tous les feeds
- `GET /api/gtfsfeeds/{id}` - Récupère un feed par ID
- `GET /api/gtfsfeeds/{id}/networks` - Récupère les réseaux d'un feed
- `POST /api/gtfsfeeds` - Crée un nouveau feed
- `PUT /api/gtfsfeeds/{id}` - Met à jour un feed
- `DELETE /api/gtfsfeeds/{id}` - Supprime un feed
- `POST /api/gtfsfeeds/{id}/import` - Lance l'import d'un feed

### Health

- `GET /health` - Status de santé complet
- `GET /health/live` - Liveness probe
- `GET /health/ready` - Readiness probe

## Job de synchronisation

Un job Quartz s'exécute quotidiennement à 2h du matin pour synchroniser tous les feeds ayant l'auto-sync activé.

Configuration dans `GtfsSyncJob.cs` :
- Cron : `0 0 2 * * ?` (tous les jours à 2h00)
- Gestion des échecs (max 5 tentatives)
- Délai entre feeds : 5 secondes

## Développement

### Structure des projets

```
DataIngestor/
├── DataIngestor.Domain/          # Couche domaine
│   ├── Entities/
│   ├── ValueObjects/
│   ├── Enums/
│   ├── Repositories/
│   └── Services/
├── DataIngestor.Application/     # Couche application
│   ├── Commands/
│   ├── Queries/
│   ├── Handlers/
│   ├── DTOs/
│   └── Validators/
├── DataIngestor.Infrastructure/  # Couche infrastructure
│   ├── Persistence/
│   ├── Repositories/
│   ├── Services/
│   └── BackgroundJobs/
├── DataIngestor.API/             # Couche présentation
│   ├── Controllers/
│   ├── Program.cs
│   └── appsettings.json
└── Dockerfile
```

### Ajouter une nouvelle source de données

1. Créer une nouvelle commande dans `Application/Commands/`
2. Créer le handler correspondant dans `Application/Handlers/`
3. Implémenter le parser dans `Infrastructure/Services/`
4. Ajouter les endpoints dans `API/Controllers/`

### Tests

```bash
# Exécuter les tests unitaires
dotnet test

# Avec couverture de code
dotnet test /p:CollectCoverage=true /p:CoverageReportFormat=opencover
```

## Technologies utilisées

- **Framework** : ASP.NET Core 8.0
- **ORM** : Entity Framework Core 8.0
- **Base de données** : PostgreSQL + PostGIS (NetTopologySuite)
- **CQRS/Mediator** : MediatR
- **Validation** : FluentValidation
- **Logging** : Serilog
- **Observabilité** : OpenTelemetry
- **Resilience** : Polly
- **Background Jobs** : Quartz.NET
- **CSV Parsing** : CsvHelper
- **API Documentation** : Swagger/OpenAPI

## Licence

Copyright © 2024 MaaS France
