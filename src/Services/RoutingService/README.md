# Routing Service

Microservice pour le calcul d'itinéraires multimodaux avec optimisation multi-critères.

## Fonctionnalités

- **Calcul d'itinéraires multimodaux** : Combine plusieurs modes de transport (marche, vélo, bus, métro, train, voiture, etc.)
- **Optimisation multi-critères** : Optimise selon le temps, le coût, l'empreinte carbone, le confort et les calories brûlées
- **Profils d'optimisation prédéfinis** :
  - **Fastest** : Minimise le temps de trajet
  - **Cheapest** : Minimise le coût
  - **Greenest** : Minimise l'empreinte carbone
  - **Healthiest** : Maximise l'activité physique
  - **Balanced** : Équilibre tous les critères
  - **Custom** : Poids personnalisés
- **Enrichissement temps réel** : Intègre les retards, l'affluence et les données en temps réel
- **Cache Redis** : Cache les itinéraires fréquemment demandés
- **Analytics** : Stocke l'historique des recherches pour analyse

## Architecture

```
RoutingService/
├── RoutingService.Domain/          # Entités, Value Objects, Interfaces
│   ├── Entities/
│   │   ├── Itinerary.cs           # Itinéraire complet
│   │   ├── Leg.cs                 # Segment d'itinéraire
│   │   └── Step.cs                # Étape de navigation
│   ├── ValueObjects/
│   │   ├── Journey.cs             # Demande de trajet
│   │   └── TransportMode.cs       # Modes de transport
│   └── Services/
│       ├── IRoutingEngine.cs
│       └── IMultiCriteriaOptimizer.cs
│
├── RoutingService.Application/     # Commands, Queries, DTOs, Handlers
│   ├── Commands/
│   │   └── PlanJourneyCommand.cs
│   ├── Queries/
│   │   └── GetItineraryQuery.cs
│   ├── DTOs/
│   ├── Handlers/
│   ├── Validators/
│   └── Profiles/
│
├── RoutingService.Infrastructure/  # Implémentations concrètes
│   ├── Engines/
│   │   ├── OpenTripPlannerClient.cs  # Client OTP
│   │   └── OsrmClient.cs             # Client OSRM
│   ├── Services/
│   │   ├── RoutingOrchestrator.cs    # Orchestrateur principal
│   │   └── MultiCriteriaOptimizer.cs # Optimisation multi-critères
│   ├── Enrichment/
│   │   ├── RealtimeEnricher.cs       # Données temps réel
│   │   ├── FareEnricher.cs           # Tarifs
│   │   ├── CarbonCalculator.cs       # Empreinte carbone
│   │   └── ComfortScorer.cs          # Score de confort
│   ├── Caching/
│   │   └── RoutingCacheService.cs    # Cache Redis
│   └── Persistence/
│       ├── RoutingDbContext.cs
│       └── ItineraryRepository.cs
│
└── RoutingService.API/             # API REST
    ├── Controllers/
    │   └── RoutingController.cs
    ├── Program.cs
    └── appsettings.json
```

## Dépendances externes

### Moteurs de routing

1. **OpenTripPlanner (OTP)** : Routing multimodal pour transport public
   - URL par défaut : `http://localhost:8080`
   - Nécessite des données GTFS
   - Documentation : https://docs.opentripplanner.org

2. **OSRM (Open Source Routing Machine)** : Routing pour voiture/vélo/marche
   - URL par défaut : `http://localhost:5000`
   - Nécessite des données OSM
   - Documentation : http://project-osrm.org

### Services internes

- **Realtime-Service** : Données temps réel (retards, affluence)
- **Data-Ingestor** : Données tarifaires
- **Geocoding-Service** : Résolution adresses → coordonnées

### Infrastructure

- **PostgreSQL** : Stockage historique des recherches
- **Redis** : Cache des itinéraires

## API Endpoints

### POST /api/routing/plan
Calcule des itinéraires pour un trajet donné.

**Request Body:**
```json
{
  "origin": {
    "latitude": 48.8566,
    "longitude": 2.3522,
    "name": "Paris"
  },
  "destination": {
    "latitude": 48.8738,
    "longitude": 2.2950,
    "name": "La Défense"
  },
  "departureTime": "2024-01-15T08:00:00Z",
  "allowedModes": ["Walk", "Metro", "Bus"],
  "profile": "Fastest",
  "preferences": {
    "maxTransfers": 2,
    "maxWalkDistance": 1000,
    "walkSpeed": 5.0,
    "accessibleOnly": false
  }
}
```

**Response:**
```json
{
  "itineraries": [
    {
      "id": "123e4567-e89b-12d3-a456-426614174000",
      "departureTime": "2024-01-15T08:00:00Z",
      "arrivalTime": "2024-01-15T08:25:00Z",
      "totalDurationSeconds": 1500,
      "totalDistanceMeters": 8500,
      "numberOfTransfers": 1,
      "legs": [...],
      "metrics": {
        "totalCost": 1.90,
        "totalCarbonGrams": 120,
        "totalCaloriesBurned": 45,
        "comfortScore": 75
      },
      "overallScore": 85.5
    }
  ],
  "totalResults": 3,
  "searchTime": "2024-01-15T07:55:00Z"
}
```

### GET /api/routing/itineraries/{id}
Récupère un itinéraire par son ID.

### GET /api/routing/health
Health check endpoint.

## Algorithme multi-critères

Le score global est calculé selon la formule :

```
Score = α×temps + β×coût + γ×carbone + δ×confort + ε×calories
```

Où α, β, γ, δ, ε sont les poids configurables (somme = 1.0).

### Normalisation des critères

Chaque critère est normalisé entre 0 et 100 :
- **Temps** : Plus court = meilleur score
- **Coût** : Moins cher = meilleur score
- **Carbone** : Moins d'émissions = meilleur score
- **Confort** : Score basé sur correspondances, temps d'attente, distance de marche
- **Calories** : Plus d'activité = meilleur score (pour profil "Healthiest")

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "RoutingDb": "Host=localhost;Database=routing_db;Username=postgres;Password=postgres",
    "Redis": "localhost:6379"
  },
  "OpenTripPlanner": {
    "BaseUrl": "http://localhost:8080"
  },
  "OSRM": {
    "BaseUrl": "http://localhost:5000"
  }
}
```

## Déploiement

### Avec Docker Compose

```bash
cd src/Services/RoutingService
docker-compose up -d
```

### Migration de base de données

```bash
cd RoutingService.Infrastructure
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Technologies utilisées

- **.NET 8**
- **MediatR** : CQRS pattern
- **FluentValidation** : Validation
- **AutoMapper** : Mapping DTOs
- **Refit** : Clients HTTP typés
- **Polly** : Resilience et retry policies
- **Entity Framework Core** : ORM
- **PostgreSQL** : Base de données
- **Redis** : Cache
- **Serilog** : Logging

## Émissions de CO2 par mode de transport

| Mode | g CO2/km |
|------|----------|
| Marche | 0 |
| Vélo | 0 |
| Vélo électrique | 5 |
| Métro | 14 |
| TGV | 14 |
| Tramway | 32 |
| Train régional | 41 |
| Bus | 68 |
| Covoiturage | 96 |
| Ferry | 115 |
| Voiture | 192 |

## Calories brûlées par mode actif

| Mode | kcal/h |
|------|--------|
| Marche (5 km/h) | 280 |
| Vélo électrique | 250 |
| Vélo (15 km/h) | 450 |
| Trottinette | 150 |

## License

MIT
