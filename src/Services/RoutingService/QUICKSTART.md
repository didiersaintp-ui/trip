# Quick Start Guide - Routing Service

## Prérequis

- .NET 8 SDK
- Docker et Docker Compose
- PostgreSQL
- Redis
- OpenTripPlanner (optionnel, pour transport public)
- OSRM (optionnel, pour voiture/vélo/marche)

## Installation rapide avec Docker

### 1. Lancer l'infrastructure (PostgreSQL + Redis)

```bash
cd src/Services/RoutingService
docker-compose up -d postgres redis
```

### 2. Appliquer les migrations de base de données

```bash
cd RoutingService.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../RoutingService.API
dotnet ef database update --startup-project ../RoutingService.API
```

### 3. Lancer le service

**Option A : Avec Docker**
```bash
docker-compose up routing-service
```

**Option B : En développement local**
```bash
cd RoutingService.API
dotnet run
```

Le service sera disponible sur : http://localhost:5004 (Docker) ou http://localhost:5000 (local)

## Configuration des moteurs de routing

### OpenTripPlanner (Transport public)

1. **Télécharger les données GTFS** pour votre région
2. **Créer le répertoire de données** :
   ```bash
   mkdir -p otp-data/graphs/default
   ```
3. **Copier les fichiers GTFS** dans `otp-data/graphs/default/`
4. **Construire le graphe** :
   ```bash
   docker run -v $(pwd)/otp-data:/var/opentripplanner \
     opentripplanner/opentripplanner:latest \
     --build --save /var/opentripplanner/graphs/default
   ```
5. **Lancer OTP** :
   ```bash
   docker run -p 8080:8080 \
     -v $(pwd)/otp-data:/var/opentripplanner \
     opentripplanner/opentripplanner:latest \
     --load /var/opentripplanner/graphs/default
   ```

### OSRM (Voiture/Vélo/Marche)

1. **Télécharger les données OSM** pour votre région :
   ```bash
   wget http://download.geofabrik.de/europe/france-latest.osm.pbf
   ```

2. **Pré-traiter les données** :
   ```bash
   mkdir osrm-data

   # Pour le profil "driving" (voiture)
   docker run -t -v $(pwd)/osrm-data:/data osrm/osrm-backend:latest \
     osrm-extract -p /opt/car.lua /data/france-latest.osm.pbf

   docker run -t -v $(pwd)/osrm-data:/data osrm/osrm-backend:latest \
     osrm-partition /data/france-latest.osrm

   docker run -t -v $(pwd)/osrm-data:/data osrm/osrm-backend:latest \
     osrm-customize /data/france-latest.osrm
   ```

3. **Lancer OSRM** :
   ```bash
   docker run -p 5000:5000 \
     -v $(pwd)/osrm-data:/data \
     osrm/osrm-backend:latest \
     osrm-routed --algorithm mld /data/france-latest.osrm
   ```

## Test de l'API

### 1. Vérifier la santé du service

```bash
curl http://localhost:5004/health
```

### 2. Planifier un trajet

```bash
curl -X POST http://localhost:5004/api/routing/plan \
  -H "Content-Type: application/json" \
  -d '{
    "origin": {
      "latitude": 48.8566,
      "longitude": 2.3522,
      "name": "Paris - Notre-Dame"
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
      "maxWalkDistance": 1000
    }
  }'
```

### 3. Récupérer un itinéraire par ID

```bash
curl http://localhost:5004/api/routing/itineraries/{id}
```

## Interface Swagger

Accédez à l'interface Swagger pour tester l'API interactivement :
- **URL** : http://localhost:5004 (ou http://localhost:5000 en local)

## Profils d'optimisation

### Fastest (Plus rapide)
Minimise le temps de trajet total.

```json
{
  "profile": "Fastest"
}
```

### Cheapest (Moins cher)
Minimise le coût total du trajet.

```json
{
  "profile": "Cheapest"
}
```

### Greenest (Plus écologique)
Minimise l'empreinte carbone.

```json
{
  "profile": "Greenest"
}
```

### Healthiest (Plus actif)
Maximise l'activité physique (marche, vélo).

```json
{
  "profile": "Healthiest"
}
```

### Custom (Personnalisé)
Poids personnalisés pour chaque critère.

```json
{
  "profile": "Custom",
  "preferences": {
    "customWeights": {
      "time": 0.3,
      "cost": 0.3,
      "carbon": 0.2,
      "comfort": 0.1,
      "calories": 0.1
    }
  }
}
```

## Modes de transport disponibles

- `Walk` : Marche à pied
- `Bike` : Vélo personnel
- `EBike` : Vélo électrique
- `BikeShare` : Vélo en libre-service
- `Scooter` : Trottinette
- `ScooterShare` : Trottinette en libre-service
- `Bus` : Bus
- `Tram` : Tramway
- `Metro` : Métro
- `Train` : Train régional
- `HighSpeedTrain` : TGV
- `Ferry` : Ferry
- `Car` : Voiture
- `Carpool` : Covoiturage
- `Taxi` : Taxi
- `RideShare` : VTC (Uber, etc.)

## Structure de la réponse

```json
{
  "itineraries": [
    {
      "id": "guid",
      "departureTime": "2024-01-15T08:00:00Z",
      "arrivalTime": "2024-01-15T08:25:00Z",
      "totalDurationSeconds": 1500,
      "totalDistanceMeters": 8500,
      "numberOfTransfers": 1,
      "overallScore": 85.5,
      "metrics": {
        "totalCost": 1.90,
        "totalCarbonGrams": 120,
        "totalCaloriesBurned": 45,
        "comfortScore": 75,
        "detailedScores": {
          "timeScore": 90,
          "costScore": 85,
          "carbonScore": 80,
          "comfortScore": 75,
          "caloriesScore": 70
        }
      },
      "legs": [
        {
          "mode": "Walk",
          "startLocation": {...},
          "endLocation": {...},
          "startTime": "2024-01-15T08:00:00Z",
          "endTime": "2024-01-15T08:05:00Z",
          "durationSeconds": 300,
          "distanceMeters": 400,
          "steps": [...]
        },
        {
          "mode": "Metro",
          "transit": {
            "lineName": "Ligne 1",
            "lineShortName": "1",
            "lineColor": "#FFCD00",
            "departureStop": "Châtelet",
            "arrivalStop": "La Défense",
            "headsign": "La Défense",
            "numberOfStops": 8,
            "realtimeDelay": 0
          }
        }
      ]
    }
  ]
}
```

## Variables d'environnement

```bash
# Base de données
ConnectionStrings__RoutingDb="Host=localhost;Database=routing_db;Username=postgres;Password=postgres"

# Redis
ConnectionStrings__Redis="localhost:6379"

# OpenTripPlanner
OpenTripPlanner__BaseUrl="http://localhost:8080"

# OSRM
OSRM__BaseUrl="http://localhost:5000"

# Logging
Seq__ServerUrl="http://localhost:5341"
```

## Troubleshooting

### Problème : "No routing engines available"

**Solution** : Vérifiez que OTP ou OSRM sont lancés et accessibles.

```bash
# Test OTP
curl http://localhost:8080/otp/routers/default

# Test OSRM
curl http://localhost:5000/route/v1/driving/2.3522,48.8566;2.2950,48.8738
```

### Problème : "Database connection failed"

**Solution** : Vérifiez que PostgreSQL est lancé et accessible.

```bash
docker-compose logs postgres
```

### Problème : "Redis connection failed"

**Solution** : Vérifiez que Redis est lancé.

```bash
docker-compose logs redis
```

## Logs

Les logs sont envoyés vers :
- **Console** : Logs en temps réel
- **Seq** : Dashboard de logs sur http://localhost:5341 (si configuré)

## Performance

### Cache Redis

Le service cache les itinéraires pendant 15 minutes pour :
- Même origine/destination (précision 11m)
- Même heure de départ (arrondi à 5 minutes)
- Même profil et modes de transport

### Optimisations

- Les appels aux moteurs de routing sont parallélisés
- Retry automatique avec backoff exponentiel (Polly)
- Timeout de 30 secondes par moteur

## Support

Pour toute question ou problème, consultez :
- Documentation complète : `README.md`
- Issues GitHub : [lien vers repo]
