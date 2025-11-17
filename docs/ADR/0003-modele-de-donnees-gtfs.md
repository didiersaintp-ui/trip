# ADR-0003 : Modèle de Données pour GTFS et Sources de Transport

## Statut
Accepté

## Contexte
Nous devons concevoir un modèle de données capable de :
- Stocker les données GTFS de plus de 1000 réseaux de transport en France
- Supporter les extensions GTFS (GTFS-RT, GTFS-Fares, NeTEx)
- Permettre des requêtes spatiales performantes
- Gérer le versioning des données (mises à jour quotidiennes)
- Supporter la recherche et le filtrage rapides

## Décision

### Base de Données
**PostgreSQL 16 + PostGIS 3.4**

Raisons :
- Support natif des types géographiques (POINT, LINESTRING, POLYGON)
- Index spatiaux (GiST, BRIN) pour des performances optimales
- Support JSON/JSONB pour les données semi-structurées
- Transactions ACID
- Extensions riches (pg_trgm pour la recherche floue, etc.)

### Schéma Principal

```sql
-- Networks (Réseaux de transport)
CREATE TABLE networks (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    gtfs_feed_id VARCHAR(255) UNIQUE NOT NULL,
    name VARCHAR(255) NOT NULL,
    url TEXT,
    timezone VARCHAR(50) NOT NULL,
    lang VARCHAR(10),
    phone VARCHAR(50),
    fare_url TEXT,
    version VARCHAR(50),
    valid_from DATE NOT NULL,
    valid_until DATE,
    last_updated TIMESTAMPTZ DEFAULT NOW(),
    metadata JSONB,
    is_active BOOLEAN DEFAULT true
);

-- Agencies (Opérateurs)
CREATE TABLE agencies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    gtfs_agency_id VARCHAR(255) NOT NULL,
    name VARCHAR(255) NOT NULL,
    url TEXT,
    timezone VARCHAR(50),
    lang VARCHAR(10),
    phone VARCHAR(50),
    fare_url TEXT,
    email VARCHAR(255),
    UNIQUE(network_id, gtfs_agency_id)
);

-- Routes (Lignes)
CREATE TABLE routes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    agency_id UUID REFERENCES agencies(id),
    gtfs_route_id VARCHAR(255) NOT NULL,
    short_name VARCHAR(50),
    long_name VARCHAR(255),
    route_type INT NOT NULL, -- 0=Tram, 1=Metro, 2=Rail, 3=Bus, etc.
    color VARCHAR(6),
    text_color VARCHAR(6),
    route_sort_order INT,
    continuous_pickup INT,
    continuous_drop_off INT,
    geometry GEOMETRY(LINESTRING, 4326), -- Tracé de la ligne
    UNIQUE(network_id, gtfs_route_id)
);
CREATE INDEX idx_routes_geometry ON routes USING GIST(geometry);
CREATE INDEX idx_routes_type ON routes(route_type);

-- Stops (Arrêts)
CREATE TABLE stops (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    gtfs_stop_id VARCHAR(255) NOT NULL,
    code VARCHAR(50),
    name VARCHAR(255) NOT NULL,
    description TEXT,
    location GEOGRAPHY(POINT, 4326) NOT NULL,
    zone_id VARCHAR(255),
    url TEXT,
    location_type INT DEFAULT 0, -- 0=Stop, 1=Station, 2=Entrance, 3=Node, 4=Boarding
    parent_station UUID REFERENCES stops(id),
    wheelchair_boarding INT, -- 0=Unknown, 1=Accessible, 2=Not accessible
    platform_code VARCHAR(50),
    tts_stop_name VARCHAR(255),
    UNIQUE(network_id, gtfs_stop_id)
);
CREATE INDEX idx_stops_location ON stops USING GIST(location);
CREATE INDEX idx_stops_name ON stops USING GIN(to_tsvector('french', name));
CREATE INDEX idx_stops_parent ON stops(parent_station);
CREATE INDEX idx_stops_wheelchair ON stops(wheelchair_boarding);

-- Trips (Courses)
CREATE TABLE trips (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    route_id UUID REFERENCES routes(id) ON DELETE CASCADE,
    gtfs_trip_id VARCHAR(255) NOT NULL,
    service_id VARCHAR(255) NOT NULL,
    headsign VARCHAR(255),
    short_name VARCHAR(50),
    direction_id INT,
    block_id VARCHAR(255),
    shape_id VARCHAR(255),
    wheelchair_accessible INT,
    bikes_allowed INT,
    UNIQUE(network_id, gtfs_trip_id)
);
CREATE INDEX idx_trips_route ON trips(route_id);
CREATE INDEX idx_trips_service ON trips(service_id);

-- Stop Times (Horaires)
CREATE TABLE stop_times (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    trip_id UUID REFERENCES trips(id) ON DELETE CASCADE,
    stop_id UUID REFERENCES stops(id) ON DELETE CASCADE,
    arrival_time INTERVAL NOT NULL,
    departure_time INTERVAL NOT NULL,
    stop_sequence INT NOT NULL,
    stop_headsign VARCHAR(255),
    pickup_type INT DEFAULT 0,
    drop_off_type INT DEFAULT 0,
    continuous_pickup INT,
    continuous_drop_off INT,
    shape_dist_traveled NUMERIC,
    timepoint INT DEFAULT 1,
    UNIQUE(trip_id, stop_sequence)
);
CREATE INDEX idx_stop_times_trip ON stop_times(trip_id);
CREATE INDEX idx_stop_times_stop ON stop_times(stop_id);
CREATE INDEX idx_stop_times_departure ON stop_times(departure_time);

-- Shapes (Tracés)
CREATE TABLE shapes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    shape_id VARCHAR(255) NOT NULL,
    geometry GEOMETRY(LINESTRING, 4326) NOT NULL,
    UNIQUE(network_id, shape_id)
);
CREATE INDEX idx_shapes_geometry ON shapes USING GIST(geometry);

-- Calendar (Calendriers de service)
CREATE TABLE calendar (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    service_id VARCHAR(255) NOT NULL,
    monday BOOLEAN NOT NULL,
    tuesday BOOLEAN NOT NULL,
    wednesday BOOLEAN NOT NULL,
    thursday BOOLEAN NOT NULL,
    friday BOOLEAN NOT NULL,
    saturday BOOLEAN NOT NULL,
    sunday BOOLEAN NOT NULL,
    start_date DATE NOT NULL,
    end_date DATE NOT NULL,
    UNIQUE(network_id, service_id)
);

-- Calendar Dates (Exceptions)
CREATE TABLE calendar_dates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    service_id VARCHAR(255) NOT NULL,
    date DATE NOT NULL,
    exception_type INT NOT NULL, -- 1=Added, 2=Removed
    UNIQUE(network_id, service_id, date)
);
CREATE INDEX idx_calendar_dates_date ON calendar_dates(date);

-- Fare Attributes (Tarifs)
CREATE TABLE fare_attributes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    network_id UUID REFERENCES networks(id) ON DELETE CASCADE,
    fare_id VARCHAR(255) NOT NULL,
    price NUMERIC(10, 2) NOT NULL,
    currency_type VARCHAR(3) NOT NULL,
    payment_method INT NOT NULL,
    transfers INT,
    agency_id UUID REFERENCES agencies(id),
    transfer_duration INT,
    UNIQUE(network_id, fare_id)
);

-- Realtime Data (Données temps réel)
CREATE TABLE realtime_trip_updates (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    trip_id UUID REFERENCES trips(id) ON DELETE CASCADE,
    stop_id UUID REFERENCES stops(id) ON DELETE CASCADE,
    arrival_delay INT, -- en secondes
    departure_delay INT, -- en secondes
    schedule_relationship INT, -- 0=Scheduled, 1=Skipped, 2=NoData
    timestamp TIMESTAMPTZ DEFAULT NOW(),
    vehicle_id VARCHAR(255)
);
CREATE INDEX idx_realtime_trip ON realtime_trip_updates(trip_id);
CREATE INDEX idx_realtime_timestamp ON realtime_trip_updates(timestamp);

-- Partitionnement par date pour les données temps réel
-- (à implémenter avec pg_partman pour l'auto-maintenance)

CREATE TABLE realtime_vehicle_positions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    trip_id UUID REFERENCES trips(id),
    route_id UUID REFERENCES routes(id),
    vehicle_id VARCHAR(255) NOT NULL,
    position GEOGRAPHY(POINT, 4326) NOT NULL,
    bearing NUMERIC(5, 2),
    speed NUMERIC(5, 2), -- m/s
    timestamp TIMESTAMPTZ DEFAULT NOW(),
    occupancy_status INT
);
CREATE INDEX idx_vehicle_positions_location ON realtime_vehicle_positions USING GIST(position);
CREATE INDEX idx_vehicle_positions_timestamp ON realtime_vehicle_positions(timestamp);
```

### Stratégie de Versioning

Les données GTFS sont mises à jour quotidiennement. Nous utilisons :
- Champ `version` dans la table `networks`
- Champs `valid_from` et `valid_until` pour gérer les périodes de validité
- Soft delete (`is_active`) plutôt que suppression physique
- Archivage des anciennes versions dans des tables `_history`

### Optimisations

1. **Index spatiaux** (GIST) sur tous les champs géographiques
2. **Index textuels** (GIN avec to_tsvector) pour la recherche de noms
3. **Partitionnement** des données temps réel par date
4. **Materialized Views** pour les requêtes fréquentes (ex: tous les arrêts d'une ville)
5. **Connection Pooling** avec PgBouncer

## Conséquences

### Positives
- Modèle normalisé respectant le standard GTFS
- Support natif des requêtes géospatiales
- Performance optimale avec les index appropriés
- Traçabilité des versions

### Négatives
- Complexité du schéma (beaucoup de tables)
- Nécessite une expertise PostgreSQL/PostGIS
- Gestion du versioning peut être complexe

## Références
- [GTFS Static Specification](https://gtfs.org/schedule/)
- [GTFS Realtime Specification](https://gtfs.org/realtime/)
- [NeTEx French Profile](http://netex-cen.eu/)
