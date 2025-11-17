# Application MaaS de Référence - France

## Vision

L'application de planification de trajets multimodaux la plus intelligente, fiable et agréable à utiliser en France.

## Architecture

Cette application suit une architecture microservices basée sur les principes du Domain-Driven Design (DDD) et utilise exclusivement des technologies open-source.

### Stack Technologique

- **Backend**: .NET 8, C# 12
- **Bases de données**: PostgreSQL 16 + PostGIS 3.4
- **Cache**: Redis 7
- **Message Broker**: RabbitMQ 3.12
- **Orchestration**: Kubernetes
- **Observabilité**: OpenTelemetry, Prometheus, Grafana, Loki, Jaeger
- **Moteurs de routage**: OpenTripPlanner (OTP), OSRM
- **Infrastructure as Code**: Terraform / Pulumi
- **CI/CD**: GitHub Actions
- **Conteneurisation**: Docker

### Microservices

1. **Data-Ingestor-Service**: Ingestion et traitement des données GTFS, GTFS-RT, NeTEx
2. **Realtime-Service**: Gestion des données temps réel (GTFS-RT, SIRI)
3. **Geocoding-Service**: Géocodage et recherche d'adresses (BAN, Nominatim)
4. **Routing-Service**: Calcul d'itinéraires multimodaux (orchestration OTP/OSRM)
5. **User-Service**: Gestion des utilisateurs et authentification (OAuth2/OpenIddict)
6. **Booking-Service**: Réservation de trajets
7. **Payment-Service**: Gestion des paiements (Stripe)
8. **Notification-Service**: Notifications push (FCM/APNS)

## Sources de Données

### Transports en Commun
- **transport.data.gouv.fr**: Source nationale de données de transport (GTFS, GTFS-RT, NeTEx)
- **API SNCF**: TGV, Intercités, TER, Transilien
- **PRIM (Île-de-France Mobilités)**: Données SIRI et NeTEx pour l'Île-de-France
- **Portails Open Data des AOM**: Lyon (TCL), Toulouse (Tisseo), Marseille (RTM), Bordeaux, etc.

### Micro-Mobilité et Partage
- **GBFS**: Vélos, trottinettes, scooters en libre-service
- **Base Nationale des Lieux de Covoiturage (BNLC)**
- **APIs Partenaires**: BlaBlaCar Daily, Karos, Citiz, etc.

### Données Routières
- **Trafic en temps réel**: TomTom, HERE, Waze for Cities
- **Stationnement**: IRVE, Indigo, Zenpark
- **Bornes de recharge**: data.gouv.fr IRVE
- **Prix carburants**: prix-carburants.gouv.fr

### Données Contextuelles
- **Cartographie**: OpenStreetMap, IGN Geoportail
- **Adresses**: Base Adresse Nationale (BAN)
- **Accessibilité PMR**: acceslibre.beta.gouv.fr
- **Météo**: OpenWeatherMap, Météo-France
- **Qualité de l'air**: PREV'AIR, AASQA

## Structure du Projet

```
.
├── src/
│   ├── Services/              # Microservices
│   │   ├── DataIngestor/
│   │   ├── RealtimeService/
│   │   ├── GeocodingService/
│   │   ├── RoutingService/
│   │   ├── UserService/
│   │   ├── BookingService/
│   │   ├── PaymentService/
│   │   └── NotificationService/
│   ├── BuildingBlocks/        # Bibliothèques partagées
│   │   ├── Common/
│   │   ├── EventBus/
│   │   └── Infrastructure/
│   └── Mobile/                # Application mobile
├── infrastructure/
│   ├── kubernetes/            # Helm charts
│   ├── terraform/             # Infrastructure as Code
│   └── docker/                # Docker Compose
├── docs/
│   └── ADR/                   # Architecture Decision Records
└── tests/
    ├── IntegrationTests/
    └── PerformanceTests/
```

## Démarrage Rapide

### Prérequis

- .NET 8 SDK
- Docker Desktop
- Kubernetes (minikube ou Docker Desktop)
- PostgreSQL 16 + PostGIS

### Développement Local

```bash
# Cloner le repository
git clone <repository-url>
cd trip

# Démarrer l'infrastructure locale
docker-compose up -d

# Restaurer les dépendances
dotnet restore

# Lancer les tests
dotnet test

# Lancer un service
cd src/Services/UserService
dotnet run
```

## Principes d'Architecture

1. **Cloud Agnostique**: Conteneurisation complète (Docker + Kubernetes)
2. **Full Open-Source**: Pas de vendor lock-in
3. **Microservices & DDD**: Découpage par domaine métier
4. **Security & Privacy by Design**: RGPD intégré dès la conception
5. **Observabilité Totale**: Logs, Métriques, Traces distribuées

## Conformité

- **RGPD**: Gestion des données personnelles conforme
- **Accessibilité**: WCAG / RGAA
- **Sécurité**: OWASP Top 10, tests d'intrusion réguliers

## Contribution

Voir [CONTRIBUTING.md](CONTRIBUTING.md) pour les guidelines de contribution.

## License

[À définir]

## Contact

[À définir]
