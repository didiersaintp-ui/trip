# RealtimeService - Guide de démarrage rapide

## Installation locale (Development)

### Prérequis
- .NET 8 SDK
- Docker & Docker Compose
- (Optionnel) Node.js pour les exemples clients

### Option 1: Docker Compose (Recommandé)

```bash
cd src/Services/RealtimeService

# Démarrer tous les services (API, Redis, PostgreSQL)
docker-compose up -d

# Vérifier les logs
docker-compose logs -f realtime-api

# L'API est disponible sur http://localhost:5050
```

Services démarrés:
- RealtimeService API: http://localhost:5050
- Swagger UI: http://localhost:5050/swagger
- SignalR Hub: ws://localhost:5050/hubs/realtime
- Redis: localhost:6379
- PostgreSQL: localhost:5433
- Redis Commander (UI): http://localhost:8081

### Option 2: Local Development

```bash
# 1. Démarrer Redis
docker run -d -p 6379:6379 redis:7-alpine

# 2. Naviguer vers l'API
cd src/Services/RealtimeService/RealtimeService.API

# 3. Restaurer les dépendances
dotnet restore

# 4. Lancer l'application
dotnet run

# L'API démarre sur http://localhost:5000
```

## Configuration des feeds

### GTFS-Realtime

Éditer `appsettings.json`:

```json
{
  "GtfsRealtime": {
    "EnablePolling": true,
    "PollingIntervalSeconds": 30,
    "Feeds": [
      {
        "Url": "https://api.transport.org/gtfs-rt/trip-updates",
        "Type": "TripUpdates",
        "ApiKey": "your-api-key-here"
      },
      {
        "Url": "https://api.transport.org/gtfs-rt/vehicle-positions",
        "Type": "VehiclePositions"
      },
      {
        "Url": "https://api.transport.org/gtfs-rt/alerts",
        "Type": "Alerts"
      }
    ]
  }
}
```

### SIRI (exemple IDFM Paris)

```json
{
  "Siri": {
    "EnablePolling": true,
    "PollingIntervalSeconds": 60,
    "Feeds": [
      {
        "Url": "https://prim.iledefrance-mobilites.fr/marketplace/estimated-timetable",
        "Type": "EstimatedTimetable",
        "ApiKey": "your-idfm-api-key",
        "Headers": {
          "Accept": "application/xml"
        }
      }
    ]
  }
}
```

## Test de l'API

### Health Check

```bash
curl http://localhost:5050/health
```

### REST API Examples

```bash
# Get all trip updates
curl http://localhost:5050/api/realtime/trip-updates

# Get trip updates for a specific route
curl http://localhost:5050/api/realtime/trip-updates?routeId=123

# Get all vehicle positions
curl http://localhost:5050/api/realtime/vehicle-positions

# Get vehicle positions in a bounding box (Paris)
curl "http://localhost:5050/api/realtime/vehicle-positions?minLat=48.8&minLon=2.2&maxLat=48.9&maxLon=2.4"

# Get all alerts
curl http://localhost:5050/api/realtime/alerts

# Get alerts for a route
curl http://localhost:5050/api/realtime/alerts?routeId=123
```

Ou utiliser le script fourni:

```bash
cd examples
chmod +x api-examples.sh
./api-examples.sh
```

### Swagger UI

Ouvrir http://localhost:5050/swagger dans le navigateur pour une interface interactive.

## Test SignalR

### Option 1: Client HTML (Browser)

```bash
cd examples
# Ouvrir signalr-client.html dans un navigateur
open signalr-client.html
# ou
firefox signalr-client.html
```

Interface web interactive avec:
- Connexion/déconnexion
- Souscription à des routes
- Souscription à des véhicules
- Souscription à des zones géographiques
- Affichage des updates en temps réel

### Option 2: Client Node.js

```bash
cd examples

# Installer les dépendances
npm install

# Éditer signalr-client.js pour configurer:
# - HUB_URL
# - ROUTE_ID

# Lancer le client
npm start

# Vous verrez les updates en temps réel dans la console
```

### Option 3: Test manuel avec JavaScript Console

```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:5050/hubs/realtime")
    .build();

connection.on("InitialData", data => console.log("Initial:", data));
connection.on("TripUpdate", update => console.log("Trip:", update));
connection.on("VehiclePositionUpdate", pos => console.log("Vehicle:", pos));
connection.on("AlertUpdate", alert => console.log("Alert:", alert));

await connection.start();
console.log("Connected!");

// S'abonner à une route
await connection.invoke("SubscribeToRoute", "123");

// S'abonner à un véhicule
await connection.invoke("SubscribeToVehicle", "vehicle_456");

// Se désabonner
await connection.invoke("UnsubscribeFromRoute", "123");
```

## Monitoring

### Redis Data Inspection

Via Redis Commander: http://localhost:8081

Ou via CLI:
```bash
# Se connecter à Redis
docker exec -it realtime-redis redis-cli

# Voir toutes les clés
KEYS rt:*

# Voir les trips actifs
SMEMBERS rt:all_trips

# Voir un trip spécifique
GET rt:trip:trip_123

# Voir les véhicules d'une route
SMEMBERS rt:route_vehicles:123

# Voir TTL d'une clé
TTL rt:vehicle:vehicle_456
```

### Logs

```bash
# Docker Compose
docker-compose logs -f realtime-api

# Dotnet Run
# Les logs s'affichent dans la console
```

### Métriques clés dans les logs

```
# Polling cycle
GTFS-RT polling cycle completed in 1234ms. Success: 3/3. Trips: 150, Vehicles: 75, Alerts: 5

# SignalR connections
Client connected: ABC123
Client ABC123 subscribed to route 123

# Feed fetch
Fetching GTFS-RT TripUpdates feed from https://...
Stored 150 trip updates in Redis
```

## Troubleshooting

### Problème: API ne démarre pas

```bash
# Vérifier que les ports sont disponibles
lsof -i :5050  # ou :8080 pour Docker

# Vérifier Redis
docker ps | grep redis
redis-cli ping

# Vérifier les logs
docker-compose logs realtime-api
```

### Problème: Pas de données reçues

1. **Vérifier la configuration des feeds**
   - Les URLs sont-elles correctes?
   - Les API keys sont-elles valides?
   - Le polling est-il activé?

2. **Vérifier les logs**
   ```bash
   docker-compose logs realtime-api | grep -i error
   ```

3. **Tester manuellement le feed**
   ```bash
   curl -H "Authorization: YOUR_API_KEY" https://feed-url
   ```

4. **Vérifier Redis**
   ```bash
   redis-cli KEYS rt:*
   # Doit retourner des clés si des données sont stockées
   ```

### Problème: SignalR ne se connecte pas

1. **Vérifier CORS**
   - Le domaine du client est-il autorisé?
   - Configuration dans Program.cs

2. **Vérifier l'URL du hub**
   ```
   Correct: http://localhost:5050/hubs/realtime
   Incorrect: http://localhost:5050/realtime
   ```

3. **Tester avec curl**
   ```bash
   curl -i http://localhost:5050/hubs/realtime
   # Doit retourner un code 400 (attendu pour une requête non-WebSocket)
   ```

### Problème: Performance lente

1. **Vérifier Redis memory**
   ```bash
   redis-cli INFO memory
   ```

2. **Ajuster polling interval**
   - Augmenter `PollingIntervalSeconds` dans appsettings.json

3. **Monitorer les requêtes**
   - Vérifier les logs pour les temps de fetch

## Configuration Production

### Variables d'environnement recommandées

```bash
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8080
ConnectionStrings__Redis=redis-server:6379
ConnectionStrings__RealtimeDb=Host=postgres;Database=realtime_db;...
GtfsRealtime__EnablePolling=true
GtfsRealtime__PollingIntervalSeconds=30
Siri__EnablePolling=true
Siri__PollingIntervalSeconds=60
```

### Recommandations

1. **Redis**
   - Utiliser Redis en mode cluster pour HA
   - Activer persistence (AOF)
   - Monitorer memory usage

2. **Scaling**
   - Déployer plusieurs instances de l'API
   - Utiliser Redis backplane pour SignalR
   - Load balancer devant les instances

3. **Monitoring**
   - Application Insights / Prometheus
   - Alertes sur health checks
   - Logs centralisés (ELK, Seq)

4. **Sécurité**
   - HTTPS uniquement
   - Rotation des API keys
   - Rate limiting
   - Authentication pour SignalR (si nécessaire)

## Exemples de feeds publics

### GTFS-Realtime
- **Transport for London**: https://api.tfl.gov.uk/
- **SFMTA (San Francisco)**: https://511.org/
- **TransitFeeds**: https://transitfeeds.com/

### SIRI
- **Île-de-France Mobilités**: https://prim.iledefrance-mobilites.fr/
- **SIRI UK**: http://data.bus-data.dft.gov.uk/

⚠️ **Note**: La plupart des feeds nécessitent une inscription et une API key.

## Support

- Documentation complète: `README.md`
- Architecture détaillée: `ARCHITECTURE.md`
- Issues: [GitHub repository]

## Prochaines étapes

1. ✅ Configurer vos feeds GTFS-RT ou SIRI
2. ✅ Tester l'API REST
3. ✅ Tester le streaming SignalR
4. ✅ Intégrer dans votre application
5. ✅ Monitorer et optimiser
