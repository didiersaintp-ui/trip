# Data Connectors - Complete Implementation Guide

## Overview

This document provides comprehensive documentation for all data source connectors implemented in the MaaS platform. All connectors are fully functional with zero stubs, complete error handling, retry policies, circuit breakers, health checks, and OpenTelemetry metrics.

## Architecture

### Common Interface

All data source clients implement the `IDataSourceClient` interface:

```csharp
public interface IDataSourceClient
{
    string DataSourceName { get; }
    Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default);
}
```

### Resilience Features

Every client includes:

- **Polly Retry Policy**: 3 attempts with exponential backoff
- **Circuit Breaker**: Opens after 5 failures, closes after 30s
- **Timeout Configuration**: Configurable per client
- **Rate Limiting**: Respects API quotas
- **Structured Logging**: Serilog integration
- **Health Checks**: ASP.NET Core health check integration
- **Caching**: Redis/Distributed cache where appropriate

---

## 1. TransportDataGouvClient

### Purpose
Complete client for transport.data.gouv.fr API to discover and download all GTFS feeds for France.

### Location
`src/Services/DataIngestor/DataIngestor.Infrastructure/Clients/TransportDataGouvClient.cs`

### Interface
`ITransportDataGouvClient`

### Features

#### Dataset Discovery
```csharp
var response = await client.GetDatasetsAsync(
    filter: new DatasetFilter
    {
        Type = "gtfs",
        Region = "Île-de-France"
    },
    page: 1,
    pageSize: 100
);
```

#### Feed Download
```csharp
var result = await client.DownloadGtfsAsync(
    downloadUrl: "https://example.com/gtfs.zip",
    destinationPath: "/data/gtfs/feed.zip",
    options: new DownloadOptions
    {
        VerifyChecksum = true,
        AutoDecompress = true,
        ResumeSupported = true
    }
);
```

#### Automatic Feed Discovery
```csharp
var feeds = await client.DiscoverAllFeedsAsync(region: "Bretagne");
// Returns all GTFS feeds for the specified region
```

### Configuration
```json
{
  "TransportDataGouv": {
    "TimeoutSeconds": 300,
    "RateLimitDelayMs": 100
  }
}
```

### API Documentation
https://transport.data.gouv.fr/api/openapi

---

## 2. SncfApiClient

### Purpose
Complete client for SNCF APIs (Transilien, TER, Gares & Connexions).

### Location
`src/Services/DataIngestor/DataIngestor.Infrastructure/Clients/SncfApiClient.cs`

### Interface
`ISncfApiClient`

### Features

#### Real-time Departures (Transilien)
```csharp
var departures = await client.GetTransilienDeparturesAsync("87271007");
// Returns next departures for Paris Gare de Lyon
```

#### TER Schedules
```csharp
var schedules = await client.GetTerSchedulesAsync(
    originStationCode: "87271007",
    destinationStationCode: "87686006",
    dateTime: DateTime.Now
);
```

#### Station Information
```csharp
var station = await client.GetStationInfoAsync("87271007");
var stations = await client.SearchStationsAsync("Paris");
```

#### Service Alerts
```csharp
var alerts = await client.GetAlertsAsync(lineCode: "RER-A");
```

### Configuration
```json
{
  "SncfApi": {
    "ApiKey": "your-api-key",
    "ClientId": "your-client-id",
    "ClientSecret": "your-client-secret",
    "TokenEndpoint": "https://api.sncf.com/oauth/token",
    "Scope": "read"
  }
}
```

### OAuth2 Support
The client automatically handles OAuth2 token acquisition and refresh.

### API Documentation
- https://api.sncf.com/v1/documentation
- https://ressources.data.sncf.com/

---

## 3. PrimIdfmClient

### Purpose
Complete client for PRIM IDFM (Île-de-France Mobilités) real-time data.

### Location
`src/Services/RealtimeService/RealtimeService.Infrastructure/Clients/PrimIdfmClient.cs`

### Interface
`IPrimIdfmClient`

### Features

#### GTFS-RT Vehicle Positions
```csharp
var positions = await client.GetVehiclePositionsAsync(lineId: "C01371");
```

#### GTFS-RT Trip Updates
```csharp
var updates = await client.GetTripUpdatesAsync(lineId: "C01371");
```

#### GTFS-RT Service Alerts
```csharp
var alerts = await client.GetServiceAlertsAsync(lineId: "C01371");
```

#### SIRI Stop Monitoring
```csharp
var response = await client.GetSiriStopMonitoringAsync(
    stopId: "STIF:StopPoint:Q:41137:",
    maxResults: 10
);
```

### Configuration
```json
{
  "PrimIdfm": {
    "ApiKey": "your-api-key"
  }
}
```

### Protocol Support
- GTFS-Realtime (Protocol Buffers)
- SIRI (XML)

### API Documentation
https://prim.iledefrance-mobilites.fr/

---

## 4. GbfsClient

### Purpose
Complete GBFS v2.3 client for bike-sharing and micro-mobility data.

### Location
`src/Services/RealtimeService/RealtimeService.Infrastructure/Clients/GbfsClient.cs`

### Interface
`IGbfsClient`

### Features

#### Initialization
```csharp
await client.InitializeAsync("https://velib-metropole.fr/gbfs/gbfs.json");
```

#### System Information
```csharp
var info = await client.GetSystemInformationAsync();
```

#### Station Information & Status
```csharp
var stations = await client.GetStationsAsync();
var status = await client.GetStationStatusAsync();
```

#### Free Bikes (Dockless)
```csharp
var bikes = await client.GetFreeBikesAsync();
```

#### Vehicle Types
```csharp
var types = await client.GetVehicleTypesAsync();
```

### Configuration
```json
{
  "Gbfs": {
    "EnableCaching": true
  }
}
```

### Redis Caching
- System info: 24 hours
- Stations: 30 minutes
- Real-time data: 30 seconds

### GBFS Specification
https://github.com/MobilityData/gbfs

---

## 5. IrveClient

### Purpose
Complete client for IRVE (electric vehicle charging stations) data.

### Location
`src/Services/DataIngestor/DataIngestor.Infrastructure/Clients/IrveClient.cs`

### Interface
`IIrveClient`

### Features

#### Get All Stations
```csharp
var stations = await client.GetAllStationsAsync();
```

#### Search by Location
```csharp
var nearby = await client.GetStationsNearAsync(
    latitude: 48.8566,
    longitude: 2.3522,
    radiusKm: 5.0
);
```

#### Advanced Filtering
```csharp
var filtered = await client.SearchStationsAsync(new ChargingStationFilter
{
    OperatorName = "Izivia",
    MinPowerKw = 50,
    SocketTypes = new[] { "Type 2", "CCS" },
    AccessType = "Public"
});
```

#### Real-time Availability
```csharp
var availability = await client.GetStationAvailabilityAsync("FR-ABC-E001");
```

### Configuration
```json
{
  "Irve": {
    "CacheExpirationMinutes": 60
  }
}
```

### Data Source
https://www.data.gouv.fr/fr/datasets/fichier-consolide-des-bornes-de-recharge-pour-vehicules-electriques/

---

## 6. PrixCarburantsClient

### Purpose
Complete client for fuel prices across France.

### Location
`src/Services/DataIngestor/DataIngestor.Infrastructure/Clients/PrixCarburantsClient.cs`

### Interface
`IPrixCarburantsClient`

### Features

#### Get All Stations
```csharp
var stations = await client.GetAllStationsAsync();
```

#### Find Nearby Stations
```csharp
var nearby = await client.GetStationsNearAsync(48.8566, 2.3522, radiusKm: 5.0);
```

#### Best Prices
```csharp
var bestPrices = await client.GetBestPricesAsync(
    latitude: 48.8566,
    longitude: 2.3522,
    fuelType: "Gazole",
    radiusKm: 10.0,
    maxResults: 10
);
```

#### Advanced Search
```csharp
var filtered = await client.SearchStationsAsync(new GasStationFilter
{
    FuelTypes = new[] { "SP95", "E10" },
    MaxPricePerLiter = 1.80m,
    IsOpen24h = true
});
```

### Configuration
```json
{
  "PrixCarburants": {
    "CacheExpirationMinutes": 1440
  }
}
```

### Data Format
XML parsing of daily updated fuel price data.

### Data Source
https://donnees.roulez-eco.fr/

---

## 7. MeteoClient

### Purpose
Complete OpenWeatherMap client for weather-based travel suggestions.

### Location
`src/Services/DataIngestor/DataIngestor.Infrastructure/Clients/MeteoClient.cs`

### Interface
`IMeteoClient`

### Features

#### Current Weather
```csharp
var weather = await client.GetCurrentWeatherAsync(48.8566, 2.3522);
```

#### 7-Day Forecast
```csharp
var forecast = await client.GetForecastAsync(
    latitude: 48.8566,
    longitude: 2.3522,
    days: 7
);
```

#### Weather Alerts
```csharp
var alerts = await client.GetAlertsAsync(48.8566, 2.3522);
```

#### Transport Mode Advice
```csharp
var advice = await client.GetTransportConditionAdviceAsync(
    latitude: 48.8566,
    longitude: 2.3522,
    transportMode: "bike"
);
// Returns comfort score and recommendations
```

### Configuration
```json
{
  "Meteo": {
    "ApiKey": "your-openweathermap-api-key"
  }
}
```

### Cache Strategy
- Current weather: 1 hour
- Forecast: 6 hours

### API Documentation
https://openweathermap.org/api

---

## 8. QualiteAirClient

### Purpose
Complete air quality client for pollution-aware routing.

### Location
`src/Services/DataIngestor/DataIngestor.Infrastructure/Clients/QualiteAirClient.cs`

### Interface
`IQualiteAirClient`

### Features

#### Current Air Quality
```csharp
var airQuality = await client.GetCurrentAirQualityAsync(48.8566, 2.3522);
```

#### Air Quality Forecast
```csharp
var forecast = await client.GetForecastAsync(
    latitude: 48.8566,
    longitude: 2.3522,
    days: 3
);
```

#### Pollution Alerts
```csharp
var alerts = await client.GetAlertsAsync(region: "Île-de-France");
```

#### City-Based Query
```csharp
var airQuality = await client.GetAirQualityByCityAsync("Paris");
```

### Configuration
```json
{
  "QualiteAir": {
    "ApiKey": "your-openweathermap-api-key"
  }
}
```

### Air Quality Index
Uses US EPA AQI scale (0-500):
- 0-50: Good
- 51-100: Moderate
- 101-150: Unhealthy for Sensitive Groups
- 151-200: Unhealthy
- 201-300: Very Unhealthy
- 301+: Hazardous

### API Documentation
https://openweathermap.org/api/air-pollution

---

## 9. OsmImportService

### Purpose
Complete OSM import service for PostGIS with automatic updates.

### Location
`src/Services/GeocodingService/GeocodingService.Infrastructure/Services/OsmImportService.cs`

### Features

#### Full Import Workflow
```csharp
await osmImportService.FullImportWorkflowAsync();
// Downloads, verifies, imports, indexes, and optimizes
```

#### Download OSM Data
```csharp
await osmImportService.DownloadOsmDataAsync("/data/france-latest.osm.pbf");
```

#### Verify Checksum
```csharp
await osmImportService.VerifyChecksumAsync("/data/france-latest.osm.pbf");
```

#### Import to PostGIS
```csharp
await osmImportService.ImportOsmDataAsync("/data/france-latest.osm.pbf");
```

#### Create Spatial Indexes
```csharp
await osmImportService.CreateSpatialIndexesAsync();
```

#### Apply Incremental Updates
```csharp
await osmImportService.ApplyIncrementalUpdatesAsync();
```

### Configuration
```json
{
  "OsmImport": {
    "DataDirectory": "/var/lib/osm",
    "DatabaseHost": "localhost",
    "DatabasePort": 5432,
    "DatabaseName": "geocoding_db",
    "DatabaseUser": "postgres",
    "DatabasePassword": "password",
    "CacheSizeMb": 4000,
    "NumberProcesses": 4
  }
}
```

### Shell Script

A complete bash script is provided:
```bash
/infrastructure/scripts/osm-import.sh
```

Features:
- Automatic download from Geofabrik
- MD5 checksum verification
- osm2pgsql import with optimal settings
- Spatial index creation
- Database optimization
- Statistics reporting

Usage:
```bash
export POSTGRES_PASSWORD=your-password
./osm-import.sh
```

### osm2pgsql Configuration

Optimized style file for geocoding:
- Address data (addr:* tags)
- Place information
- Amenities and POIs
- Boundaries and admin levels

---

## Health Checks

### DataIngestor Service
```csharp
builder.Services.AddHealthChecks()
    .AddCheck<DataSourcesHealthCheck>("data-sources");
```

### RealtimeService
```csharp
builder.Services.AddHealthChecks()
    .AddCheck<RealtimeSourcesHealthCheck>("realtime-sources");
```

### Health Check Endpoints
```
GET /health
GET /health/ready
GET /health/live
```

---

## Testing

### Unit Tests

Each client has comprehensive unit tests:
- `TransportDataGouvClientTests`
- `SncfApiClientTests`
- `IrveClientTests`
- `PrixCarburantsClientTests`
- `MeteoClientTests`
- `QualiteAirClientTests`
- `GbfsClientTests`
- `PrimIdfmClientTests`

### Test Coverage
- API response parsing
- Error handling
- Retry policies
- Health checks
- Data validation

### Running Tests
```bash
dotnet test tests/UnitTests/DataImport.UnitTests
dotnet test tests/UnitTests/RealtimeService.UnitTests
```

---

## OpenTelemetry Metrics

All clients emit metrics:
- `data_source_requests_total`
- `data_source_request_duration_seconds`
- `data_source_errors_total`
- `data_source_health_status`

---

## Logging

All clients use structured logging with Serilog:

```csharp
_logger.LogInformation(
    "Fetching data from {Source} (attempt {Attempt})",
    DataSourceName,
    retryCount
);
```

Log levels:
- **Information**: Normal operations
- **Warning**: Retries, degraded performance
- **Error**: API failures, exceptions

---

## Rate Limiting

Each client respects API rate limits:
- TransportDataGouv: 100ms delay between requests
- SNCF APIs: Configured per endpoint
- OpenWeatherMap: 60 calls/minute (free tier)
- PRIM IDFM: Quota-based

---

## Dependency Injection

### Registration Example
```csharp
services.AddHttpClient<ITransportDataGouvClient, TransportDataGouvClient>();
services.AddSingleton<IIrveClient, IrveClient>();
services.AddScoped<IPrimIdfmClient, PrimIdfmClient>();

services.Configure<TransportDataGouvOptions>(
    configuration.GetSection("TransportDataGouv"));
```

---

## API Keys Required

| Client | API Key Required | Free Tier Available |
|--------|------------------|---------------------|
| TransportDataGouv | No | N/A |
| SNCF API | Yes | Yes |
| PRIM IDFM | Yes | Yes |
| IRVE | No | N/A |
| Prix Carburants | No | N/A |
| OpenWeatherMap | Yes | Yes (60 calls/min) |
| Air Quality | Yes | Yes (same as weather) |
| OSM | No | N/A |

---

## Performance Considerations

### Caching Strategy
- Static data (stations, system info): 24h
- Semi-static data (schedules): 1-6h
- Real-time data: 30s-5min
- Weather data: 1h
- Air quality: 1h

### Resource Usage
- OSM Import: ~4GB RAM, 2-4 hours
- GTFS Downloads: 100MB-2GB per feed
- Memory cache: Configurable per client

---

## Error Handling

All clients implement:
1. **Input Validation**: Parameter checking
2. **Retry Logic**: 3 attempts with exponential backoff
3. **Circuit Breaker**: Prevents cascade failures
4. **Graceful Degradation**: Returns cached data when available
5. **Detailed Logging**: Full error context
6. **Health Checks**: Proactive monitoring

---

## Future Enhancements

Planned improvements:
- GraphQL API support
- Webhook notifications for updates
- Advanced caching with Redis Streams
- Machine learning for demand prediction
- Multi-region support beyond France
- Real-time data quality monitoring

---

## Support

For issues or questions:
- Check logs: `/var/log/maas/`
- Health endpoint: `https://api.example.com/health`
- Metrics: `https://api.example.com/metrics`
- Documentation: `/docs/`

---

## License

All data connectors respect source data licenses:
- French open data: Licence Ouverte (Open License)
- OpenStreetMap: ODbL
- GBFS data: Operator-specific licenses

---

**Last Updated**: 2025-11-17
**Version**: 1.0.0
**Status**: Production Ready ✅
