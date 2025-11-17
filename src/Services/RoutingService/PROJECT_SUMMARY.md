# Routing Service - Résumé du Projet

## Vue d'ensemble

Le **Routing Service** est un microservice complet pour le calcul d'itinéraires multimodaux avec optimisation multi-critères. Il combine plusieurs moteurs de routing (OpenTripPlanner pour le transport public, OSRM pour voiture/vélo/marche) et enrichit les résultats avec des métriques avancées (coût, carbone, calories, confort).

## Statistiques

- **37 fichiers C#** (~3234 lignes de code)
- **4 projets .NET** (Domain, Application, Infrastructure, API)
- **Architecture Clean Architecture** avec séparation des responsabilités
- **7 fichiers de configuration** (appsettings, Docker, etc.)

## Architecture en couches

### 1. Domain Layer (Couche métier)

**Emplacement** : `RoutingService.Domain/`

**Entités** :
- `Itinerary.cs` : Itinéraire complet avec métriques
- `Leg.cs` : Segment d'itinéraire (un mode de transport)
- `Step.cs` : Étape de navigation

**Value Objects** :
- `Journey.cs` : Demande de trajet
- `TransportMode.cs` : Enum des modes de transport (17 modes)
- `OptimizationWeights.cs` : Poids pour optimisation multi-critères
- `Location.cs` : Coordonnées géographiques

**Services (interfaces)** :
- `IRoutingEngine.cs` : Interface pour moteurs de routing
- `IMultiCriteriaOptimizer.cs` : Interface pour optimisation

### 2. Application Layer (Couche application)

**Emplacement** : `RoutingService.Application/`

**Commands & Queries** :
- `PlanJourneyCommand.cs` : Commande pour planifier un trajet
- `GetItineraryQuery.cs` : Query pour récupérer un itinéraire

**DTOs** :
- `ItineraryDto.cs`, `LegDto.cs`, `StepDto.cs`
- `LocationDto.cs`, `JourneyPreferencesDto.cs`
- `TransitInfoDto.cs`, `CriteriaScoresDto.cs`

**Handlers** :
- `PlanJourneyCommandHandler.cs` : Traite les demandes de planification
- `GetItineraryQueryHandler.cs` : Récupère les itinéraires stockés

**Validators** :
- `PlanJourneyCommandValidator.cs` : Validation FluentValidation

**Profils** :
- `MappingProfile.cs` : Profils AutoMapper

### 3. Infrastructure Layer (Couche infrastructure)

**Emplacement** : `RoutingService.Infrastructure/`

**Moteurs de routing** :
- `OpenTripPlannerClient.cs` : Client pour OTP (transport public)
- `OsrmClient.cs` : Client pour OSRM (voiture/vélo/marche)
- `IOpenTripPlannerApi.cs` : Interface Refit pour OTP
- `IOsrmApi.cs` : Interface Refit pour OSRM
- Modèles de réponse : `OtpModels.cs`, `OsrmModels.cs`

**Services** :
- `RoutingOrchestrator.cs` : Orchestre les moteurs et enrichissements
- `MultiCriteriaOptimizer.cs` : Implémentation de l'optimisation

**Enrichissement** :
- `CarbonCalculator.cs` : Calcul empreinte carbone
- `CalorieCalculator.cs` : Calcul calories brûlées
- `ComfortScorer.cs` : Calcul score de confort
- `FareEnricher.cs` : Enrichissement tarifs
- `RealtimeEnricher.cs` : Enrichissement temps réel

**Cache & Persistence** :
- `RoutingCacheService.cs` : Cache Redis
- `RoutingDbContext.cs` : DbContext EF Core
- `ItineraryRepository.cs` : Repository pattern

### 4. API Layer (Couche présentation)

**Emplacement** : `RoutingService.API/`

**Controllers** :
- `RoutingController.cs` : API REST
  - `POST /api/routing/plan` : Planification de trajet
  - `GET /api/routing/itineraries/{id}` : Récupération itinéraire
  - `GET /api/routing/health` : Health check

**Configuration** :
- `Program.cs` : Configuration ASP.NET Core
- `appsettings.json` : Configuration production
- `appsettings.Development.json` : Configuration développement

## Fonctionnalités clés

### 1. Calcul multimodal
Combine jusqu'à 17 modes de transport différents dans un seul itinéraire.

### 2. Optimisation multi-critères

**Formule** : `Score = α×temps + β×coût + γ×carbone + δ×confort + ε×calories`

**Profils prédéfinis** :
- **Fastest** : α=0.7, β=0.1, γ=0.1, δ=0.05, ε=0.05
- **Cheapest** : α=0.2, β=0.6, γ=0.1, δ=0.05, ε=0.05
- **Greenest** : α=0.15, β=0.15, γ=0.5, δ=0.1, ε=0.1
- **Healthiest** : α=0.15, β=0.15, γ=0.15, δ=0.1, ε=0.45
- **Balanced** : α=0.25, β=0.25, γ=0.25, δ=0.15, ε=0.1
- **Custom** : Poids personnalisables

### 3. Métriques calculées

**Par itinéraire** :
- Temps total (secondes)
- Distance totale (mètres)
- Coût total (€)
- Émissions CO2 (grammes)
- Calories brûlées
- Score de confort (0-100)
- Nombre de correspondances
- Distance/durée de marche

**Par segment (Leg)** :
- Informations de transit (ligne, arrêts, retards)
- Métriques individuelles

**Par étape (Step)** :
- Instructions de navigation
- Géométrie (polyline)
- Manœuvres

### 4. Enrichissement intelligent

- **Temps réel** : Retards, affluence
- **Tarifs** : Estimation des coûts par mode
- **Carbone** : Émissions selon données scientifiques
- **Confort** : Basé sur correspondances, attente, marche
- **Calories** : Calcul pour modes actifs

### 5. Performance

- **Cache Redis** : 15 minutes pour requêtes fréquentes
- **Appels parallèles** : Moteurs interrogés simultanément
- **Retry avec backoff** : Polly pour la résilience
- **Timeout** : 30 secondes par moteur

## Technologies utilisées

### Backend
- **.NET 8** : Framework principal
- **ASP.NET Core** : API REST
- **Entity Framework Core 8** : ORM
- **PostgreSQL** : Base de données
- **Redis** : Cache distribué

### Patterns & Bibliothèques
- **Clean Architecture** : Séparation des couches
- **CQRS** : MediatR pour commands/queries
- **Repository Pattern** : Abstraction de données
- **Dependency Injection** : IoC natif .NET
- **AutoMapper** : Mapping objet-objet
- **FluentValidation** : Validation
- **Refit** : Clients HTTP typés
- **Polly** : Resilience et retry
- **Serilog** : Logging structuré

### DevOps
- **Docker** : Containerisation
- **Docker Compose** : Orchestration locale
- **Health Checks** : Monitoring
- **Swagger/OpenAPI** : Documentation API

## Intégrations externes

### Moteurs de routing
1. **OpenTripPlanner** (OTP)
   - Transport public multimodal
   - Données GTFS
   - API REST GraphQL

2. **OSRM** (Open Source Routing Machine)
   - Voiture, vélo, marche
   - Données OpenStreetMap
   - API REST

### Services internes
- **Realtime-Service** : Données temps réel
- **Data-Ingestor** : Tarifs et données
- **Geocoding-Service** : Géocodage

## Données de référence

### Émissions CO2 (g/km)
| Mode | CO2/km |
|------|--------|
| Marche/Vélo | 0 |
| Vélo électrique | 5 |
| Métro/TGV | 14 |
| Tramway | 32 |
| Train régional | 41 |
| Bus | 68 |
| Covoiturage | 96 |
| Ferry | 115 |
| Voiture/Taxi | 192 |

### Calories brûlées (kcal/h)
| Mode | kcal/h |
|------|--------|
| Marche (5 km/h) | 280 |
| Vélo électrique | 250 |
| Vélo (15 km/h) | 450 |
| Trottinette | 150 |

## Fichiers de configuration

### Docker
- `Dockerfile` : Image de production
- `docker-compose.yml` : Stack complète
- `.dockerignore` : Exclusions build

### .NET
- `RoutingService.sln` : Solution Visual Studio
- `*.csproj` : Fichiers projet (4)
- `appsettings.json` : Configuration

### Documentation
- `README.md` : Documentation complète
- `QUICKSTART.md` : Guide de démarrage rapide
- `PROJECT_SUMMARY.md` : Ce fichier
- `.gitignore` : Exclusions Git

## Endpoints API

### POST /api/routing/plan
Planifie un trajet multimodal.

**Request** : `PlanJourneyCommand`
**Response** : `PlanJourneyResponse` (liste d'itinéraires)

### GET /api/routing/itineraries/{id}
Récupère un itinéraire par ID.

**Response** : `ItineraryDto`

### GET /api/routing/health
Health check.

**Response** : Status JSON

## Déploiement

### Développement local
```bash
dotnet run --project RoutingService.API
```

### Docker
```bash
docker-compose up
```

### Production
- Build image Docker
- Configuration via variables d'environnement
- Connexion à PostgreSQL et Redis
- Configuration des URLs OTP et OSRM

## Évolutions futures possibles

1. **Graphes de connaissances** : Recommandations basées sur l'historique
2. **Machine Learning** : Prédiction de temps de trajet
3. **Intégration MaaS** : Réservation directe
4. **Isochrones** : Zones accessibles en X minutes
5. **Partage d'itinéraires** : Social features
6. **Notifications** : Alertes retards/perturbations
7. **Accessibilité avancée** : PMR, malvoyants
8. **Gamification** : Points pour trajets écologiques

## Métriques de qualité

- **Couverture de tests** : À implémenter
- **Performance** : < 2s pour calcul d'itinéraire
- **Disponibilité** : > 99% (avec retry)
- **Cache hit rate** : Objectif 30-40%

## Contact & Support

Pour questions ou contributions :
- Documentation : Voir README.md
- Quick Start : Voir QUICKSTART.md
- Issues : [GitHub repository]

---

**Projet créé le** : 2024
**Version** : 1.0.0
**Licence** : MIT
