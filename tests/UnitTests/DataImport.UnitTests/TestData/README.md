# Test Data for Data Import Tests

## Overview

This directory contains test data files for validating GTFS, NeTEx, and SIRI parsers.

## Directory Structure

```
TestData/
├── GTFS/
│   ├── valid/          # Valid GTFS feeds
│   ├── malformed/      # Malformed files for error handling tests
│   ├── incomplete/     # Files with missing required fields
│   ├── invalid/        # Files with invalid data values
│   ├── large/          # Large files for performance testing
│   ├── encoding/       # Files with different encodings
│   ├── special/        # Files with special characters
│   └── complete/       # Complete GTFS feed for integration testing
├── NeTEx/
│   ├── valid/          # Valid NeTEx files
│   ├── malformed/      # Malformed XML files
│   ├── incomplete/     # Files with missing required elements
│   ├── invalid/        # Files with invalid data
│   ├── large/          # Large NeTEx files
│   ├── versioned/      # Files with version frames
│   └── complete/       # Complete NeTEx dataset
└── SIRI/
    ├── valid/          # Valid SIRI responses
    ├── malformed/      # Malformed XML
    ├── incomplete/     # Missing required fields
    ├── invalid/        # Invalid data values
    ├── large/          # Large SIRI responses
    └── localized/      # Multilingual SIRI responses
```

## Obtaining Real Test Data

### GTFS Data Sources

#### France
- **RATP (Paris)**: https://data.iledefrance-mobilites.fr/
- **SNCF (National Rail)**: https://ressources.data.sncf.com/
- **TCL (Lyon)**: https://data.grandlyon.com/
- **Tisséo (Toulouse)**: https://data.toulouse-metropole.fr/
- **RTM (Marseille)**: https://www.rtm.fr/open-data

#### International
- **TransitFeeds**: https://transitfeeds.com/ (Global GTFS repository)
- **Mobility Database**: https://database.mobilitydata.org/
- **OpenMobilityData**: https://transitfeeds.com/

### NeTEx Data Sources

#### France
- **Île-de-France Mobilités**: https://data.iledefrance-mobilites.fr/
  - Download: "Offre de transport théorique" in NeTEx format
  - Includes: Metro, RER, Tramway, Bus networks

#### Europe
- **Norway (Entur)**: https://developer.entur.org/
- **UK (BODS)**: https://data.bus-data.dft.gov.uk/
- **Netherlands (NDOV)**: https://ndovloket.nl/

### SIRI Data Sources

#### France
- **Île-de-France Mobilités - Real-time API**: https://prim.iledefrance-mobilites.fr/
  - SIRI Lite Stop Monitoring
  - SIRI Lite Vehicle Monitoring
  - SIRI General Message

#### How to Download

```bash
# GTFS - RATP
curl -o ratp_gtfs.zip "https://data.iledefrance-mobilites.fr/api/datasets/1.0/offre-horaires-tc-gtfs-idf/files/RATP_GTFS.zip"

# NeTEx - IDFM
curl -o idfm_netex.zip "https://data.iledefrance-mobilites.fr/api/datasets/1.0/offre-transport-de-la-region-ile-de-france-format-netex/files/idfm-netex.zip"

# SIRI - Real-time (requires API key)
curl -H "apikey: YOUR_API_KEY" "https://prim.iledefrance-mobilites.fr/marketplace/stop-monitoring?MonitoringRef=STIF:StopPoint:Q:41382:"
```

## Setting Up Test Data

### 1. Download Sample Data

```bash
# Create test data directories
cd tests/UnitTests/DataImport.UnitTests/TestData

# Download GTFS sample
mkdir -p GTFS/valid
curl -o GTFS/valid/sample.zip "https://transitfeeds.com/p/sample/gtfs.zip"
unzip GTFS/valid/sample.zip -d GTFS/valid/
rm GTFS/valid/sample.zip

# Download RATP GTFS for comprehensive testing
mkdir -p GTFS/complete
curl -o GTFS/complete/ratp.zip "https://data.iledefrance-mobilites.fr/api/datasets/1.0/offre-horaires-tc-gtfs-idf/files/RATP_GTFS.zip"
unzip GTFS/complete/ratp.zip -d GTFS/complete/
rm GTFS/complete/ratp.zip
```

### 2. Generate Test Files

Use the provided scripts to generate test files for error cases:

```bash
# Generate malformed files
dotnet run --project tools/TestDataGenerator -- --type malformed

# Generate large files for performance testing
dotnet run --project tools/TestDataGenerator -- --type large --size 10000
```

### 3. Validate Test Data

```bash
# Run GTFS validator
gtfs-validator --input GTFS/valid

# Run NeTEx validator
netex-validator --input NeTEx/valid
```

## Test Data Requirements

### GTFS Files

**Required files for valid feed:**
- `agency.txt`
- `stops.txt`
- `routes.txt`
- `trips.txt`
- `stop_times.txt`
- `calendar.txt` or `calendar_dates.txt`

**Optional files:**
- `fare_attributes.txt`
- `fare_rules.txt`
- `shapes.txt`
- `frequencies.txt`
- `transfers.txt`
- `feed_info.txt`

### NeTEx Files

**Required elements:**
- `PublicationDelivery`
- `dataObjects/CompositeFrame` or `SiteFrame`
- `ScheduledStopPoint`
- `Line`
- `Route`
- `ServiceJourney`

### SIRI Files

**Required elements by service:**

**Stop Monitoring:**
- `ServiceDelivery/StopMonitoringDelivery`
- `MonitoredStopVisit`
- `MonitoredVehicleJourney`

**Vehicle Monitoring:**
- `ServiceDelivery/VehicleMonitoringDelivery`
- `VehicleActivity`
- `VehicleLocation`

**General Message:**
- `ServiceDelivery/GeneralMessageDelivery`
- `InfoMessage`

## Creating Custom Test Data

### Minimal Valid GTFS

Create a minimal valid GTFS feed for basic testing:

**agency.txt:**
```csv
agency_id,agency_name,agency_url,agency_timezone
TEST,Test Transit,http://test.com,Europe/Paris
```

**stops.txt:**
```csv
stop_id,stop_name,stop_lat,stop_lon
STOP1,Stop 1,48.8566,2.3522
STOP2,Stop 2,48.8606,2.3376
```

**routes.txt:**
```csv
route_id,agency_id,route_short_name,route_long_name,route_type
R1,TEST,1,Test Route,3
```

**trips.txt:**
```csv
route_id,service_id,trip_id
R1,WD,TRIP1
```

**stop_times.txt:**
```csv
trip_id,arrival_time,departure_time,stop_id,stop_sequence
TRIP1,08:00:00,08:00:00,STOP1,1
TRIP1,08:15:00,08:15:00,STOP2,2
```

**calendar.txt:**
```csv
service_id,monday,tuesday,wednesday,thursday,friday,saturday,sunday,start_date,end_date
WD,1,1,1,1,1,0,0,20240101,20241231
```

## Performance Testing Data

For performance tests, you need large datasets:

- **Small**: 100-1,000 stops, 10-50 routes
- **Medium**: 1,000-10,000 stops, 50-200 routes
- **Large**: 10,000+ stops, 200+ routes

Generate using:
```bash
dotnet run --project tools/TestDataGenerator -- \
  --type gtfs \
  --stops 10000 \
  --routes 500 \
  --output GTFS/large/
```

## Continuous Integration

Test data is **NOT committed to Git** due to size. CI/CD pipeline should:

1. Download sample data during build
2. Generate test files on-the-fly
3. Cache downloaded data between runs

See `.github/workflows/test.yml` for configuration.

## License and Attribution

Test data from public transit agencies:
- Must comply with their license terms
- Often requires attribution
- Check individual agency policies

Sample/generated data:
- Created for testing purposes only
- Not representative of real transit networks
