# Geocoding Service

Service de géocodage et recherche d'adresses pour l'application Trip Planner.

## Architecture

Le service suit une architecture Clean Architecture avec 4 couches :

- **GeocodingService.Domain** : Entités, ValueObjects, et interfaces métier
- **GeocodingService.Application** : Logique applicative (Queries, Handlers, DTOs, Validators)
- **GeocodingService.Infrastructure** : Implémentations concrètes (DbContext, Clients API, Services)
- **GeocodingService.API** : Points d'entrée REST API

## Fonctionnalités

### Endpoints

#### POST /api/geocoding/search
Recherche d'adresse textuelle.

**Request:**
```json
{
  "query": "1 rue de Rivoli, Paris",
  "limit": 10,
  "boundingBox": {
    "minLatitude": 48.8,
    "minLongitude": 2.2,
    "maxLatitude": 48.9,
    "maxLongitude": 2.4
  }
}
```

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "id": "...",
      "formattedAddress": "1 Rue de Rivoli, 75001 Paris",
      "coordinates": {
        "latitude": 48.857,
        "longitude": 2.336
      },
      "houseNumber": "1",
      "street": "Rue de Rivoli",
      "postalCode": "75001",
      "city": "Paris",
      "country": "France",
      "countryCode": "FR",
      "confidence": 0.99,
      "source": "BAN",
      "type": "housenumber"
    }
  ],
  "count": 1
}
```

#### POST /api/geocoding/reverse
Géocodage inverse : trouve l'adresse à partir de coordonnées.

**Request:**
```json
{
  "latitude": 48.8566,
  "longitude": 2.3522
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "formattedAddress": "Place de l'Hôtel de Ville, 75004 Paris",
    "coordinates": {
      "latitude": 48.8566,
      "longitude": 2.3522
    },
    "city": "Paris",
    "postalCode": "75004",
    "confidence": 0.95,
    "source": "BAN"
  }
}
```

#### POST /api/geocoding/autocomplete
Autocomplétion d'adresse pour la saisie utilisateur.

**Request:**
```json
{
  "query": "1 rue de Riv",
  "limit": 5,
  "proximity": {
    "latitude": 48.8566,
    "longitude": 2.3522
  }
}
```

#### POST /api/geocoding/places/search
Recherche de lieux d'intérêt (POI).

#### POST /api/geocoding/places/nearby
Recherche de lieux à proximité d'un point.

## Stratégie de géocodage

Le service utilise une approche multi-sources avec fallback :

1. **BAN (Base Adresse Nationale)** - Source primaire
   - API officielle française
   - Gratuite et performante
   - Données de haute qualité
   - URL: https://api-adresse.data.gouv.fr/

2. **Nominatim (OpenStreetMap)** - Fallback
   - Peut être auto-hébergé
   - Couverture mondiale
   - Données communautaires OSM

3. **PostGIS + OSM** - Cache local
   - Import des données OpenStreetMap France
   - Requêtes spatiales rapides
   - Disponibilité hors-ligne

## Technologies

- **.NET 8.0**
- **PostgreSQL 16 + PostGIS 3.4** : Base de données spatiale
- **Redis** : Cache distribué
- **NetTopologySuite** : Géométries spatiales
- **Refit** : Clients HTTP typés
- **Polly** : Résilience et retry policies
- **MediatR** : Pattern CQRS
- **FluentValidation** : Validation des requêtes
- **AutoMapper** : Mapping DTO/Entities

## Configuration

### Variables d'environnement

```bash
ConnectionStrings__GeocodingDb="Host=localhost;Port=5432;Database=geocoding_db;Username=postgres;Password=postgres"
ConnectionStrings__Redis="localhost:6379"
Nominatim__BaseUrl="https://nominatim.openstreetmap.org"
```

### Base de données

La base de données PostgreSQL doit avoir l'extension PostGIS activée :

```sql
CREATE DATABASE geocoding_db;
\c geocoding_db
CREATE EXTENSION postgis;
```

## Démarrage

### Avec Docker Compose

```bash
cd src/Services/GeocodingService
docker-compose up -d
```

Le service sera disponible sur http://localhost:5003

### En local

```bash
# Restaurer les packages
dotnet restore

# Appliquer les migrations
cd GeocodingService.API
dotnet ef database update --project ../GeocodingService.Infrastructure

# Lancer l'application
dotnet run
```

## Import des données OSM

Pour importer les données OpenStreetMap France dans PostGIS :

```bash
# Télécharger les données France
wget https://download.geofabrik.de/europe/france-latest.osm.pbf

# Importer avec osm2pgsql
osm2pgsql -c -d geocoding_db \
  --slim -C 4000 \
  --hstore \
  --multi-geometry \
  france-latest.osm.pbf
```

## Cache

Le service utilise un cache Redis agressif car les adresses changent rarement :

- **Durée de vie par défaut** : 30 jours
- **Clés de cache** :
  - `geocoding:search:{query}:{limit}` - Recherche d'adresse
  - `geocoding:reverse:{lat}:{lon}` - Géocodage inverse
  - `geocoding:places:{query}:{category}:{limit}` - Recherche de lieux

## Performance

- **Cache Redis** : Réponse < 10ms pour les requêtes en cache
- **BAN API** : ~50-200ms
- **Nominatim** : ~100-500ms
- **PostGIS** : ~10-50ms pour les requêtes spatiales locales

## Limites

- **BAN** : Adresses françaises uniquement
- **Nominatim public** : 1 requête/seconde (rate limit OSM)
- **Solution** : Auto-héberger Nominatim ou importer dans PostGIS

## TODO

- [ ] Implémenter la recherche de lieux dans PostGIS
- [ ] Implémenter la recherche spatiale (nearby) dans PostGIS
- [ ] Ajouter le support d'IGN Geoportail
- [ ] Automatiser l'import OSM
- [ ] Ajouter des tests unitaires et d'intégration
- [ ] Monitoring et métriques (Prometheus)

## Licence

Propriétaire - Trip Planner
