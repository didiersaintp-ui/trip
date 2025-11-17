# Background Jobs Configuration

## Overview

La plateforme MaaS utilise Quartz.NET pour la gestion des jobs de synchronisation et de maintenance. Tous les jobs sont production-ready avec gestion d'erreurs complète, monitoring, et alertes.

## Architecture

### Infrastructure Commune

Tous les jobs héritent de `BaseJob` qui fournit :

- **Distributed Lock** : Verrous Redis pour éviter les exécutions concurrentes
- **Retry Policy** : Retry automatique avec backoff exponentiel
- **Metrics** : OpenTelemetry pour traçage et métriques
- **Logging** : Logging structuré avec Serilog
- **Error Handling** : Gestion d'erreurs robuste avec rollback
- **Alerting** : Alertes automatiques en cas d'échec

### Composants Clés

```
BuildingBlocks/Infrastructure/BackgroundJobs/
├── BaseJob.cs                        # Classe de base pour tous les jobs
├── IDistributedLockService.cs        # Interface de lock distribué
├── RedisDistributedLockService.cs    # Implémentation Redis
├── JobMetrics.cs                     # Métriques des jobs
├── CleanupJob.cs                     # Job de nettoyage
└── HealthCheckJob.cs                 # Job de monitoring
```

## Jobs Disponibles

### 1. GtfsSyncJob (DataIngestor)

**Description** : Synchronisation automatique des flux GTFS

**Fonctionnalités** :
- Découverte automatique via transport.data.gouv.fr
- Vérification de version (ETag/Last-Modified)
- Téléchargement et extraction ZIP
- Validation complète (GtfsValidator)
- Nettoyage (GtfsCleaner)
- Import transactionnel dans PostgreSQL
- Versioning (garde 3 versions)
- Rollback automatique en cas d'erreur
- Parallélisation (max 5 feeds simultanés)

**Schedule** : Tous les jours à 2h du matin
**Cron** : `0 0 2 * * ?`
**Lock** : Oui (2 heures max)
**Timeout** : 2 heures

### 2. GtfsRealtimeSyncJob (RealtimeService)

**Description** : Polling des flux GTFS-RT pour données temps réel

**Fonctionnalités** :
- Polling toutes les 45 secondes
- Parsing Protocol Buffer (TripUpdate, VehiclePosition, Alert)
- Validation avec GTFS statique
- Stockage Redis (TTL 90s)
- Publication SignalR
- Détection feeds inactifs (timeout > 5 min)
- Fallback données théoriques

**Schedule** : Toutes les 45 secondes
**Cron** : `0/45 * * * * ?`
**Lock** : Oui (2 minutes max)
**Timeout** : 1 minute

### 3. SiriSyncJob (RealtimeService)

**Description** : Polling des flux SIRI (PRIM IDFM)

**Fonctionnalités** :
- Polling toutes les 60 secondes
- Parsing SOAP/XML
- Mapping vers modèle unifié
- Stockage Redis (TTL 120s)
- Gestion erreurs SOAP
- Retry avec backoff exponentiel

**Schedule** : Toutes les 60 secondes
**Cron** : `0 * * * * ?`
**Lock** : Oui (2 minutes max)
**Timeout** : 1 minute

### 4. NetexSyncJob (DataIngestor)

**Description** : Import périodique NeTEx (tarifs)

**Fonctionnalités** :
- Découverte datasets NeTEx
- Validation XSD
- Import tarifs complexes
- Mise à jour incrémentale

**Schedule** : Tous les jours à 3h du matin
**Cron** : `0 0 3 * * ?`
**Lock** : Oui (1 heure max)
**Timeout** : 1 heure

### 5. GbfsSyncJob (RealtimeService)

**Description** : Synchronisation GBFS (micro-mobilité)

**Fonctionnalités** :
- Polling toutes les 20 secondes
- Auto-discovery GBFS
- Stockage positions véhicules
- Détection véhicules déplacés
- Calcul zones haute densité

**Schedule** : Toutes les 20 secondes
**Cron** : `0/20 * * * * ?`
**Lock** : Oui (1 minute max)
**Timeout** : 30 secondes

### 6. OsmUpdateJob (GeocodingService)

**Description** : Mise à jour données OpenStreetMap

**Fonctionnalités** :
- **Quotidien** : Mise à jour incrémentale (diffs)
- **Hebdomadaire** : Import complet France
- Application dans PostGIS
- Rebuild index si nécessaire
- Backup avant import complet
- Rollback en cas d'erreur

**Schedule** :
- Incrémental : Tous les jours à 4h du matin (`0 0 4 * * ?`)
- Complet : Tous les dimanches à 1h du matin (`0 0 1 ? * SUN`)

**Lock** : Oui (4 heures max)
**Timeout** : 4 heures

### 7. IrveUpdateJob (DataIngestor)

**Description** : Mise à jour bornes de recharge électrique

**Fonctionnalités** :
- Téléchargement données consolidées
- Détection nouvelles bornes
- Mise à jour statut (disponible, en panne)
- Indexation géographique
- Suivi des changements

**Schedule** : Tous les jours à 5h du matin
**Cron** : `0 0 5 * * ?`
**Lock** : Oui (30 minutes max)
**Timeout** : 30 minutes

### 8. PrixCarburantsUpdateJob (DataIngestor)

**Description** : Mise à jour prix des carburants

**Fonctionnalités** :
- Téléchargement XML instantané
- Parsing et validation
- Calcul variations de prix
- Stockage historique
- Détection anomalies

**Schedule** : Tous les jours à 6h du matin
**Cron** : `0 0 6 * * ?`
**Lock** : Oui (30 minutes max)
**Timeout** : 30 minutes

### 9. CleanupJob (Tous services)

**Description** : Nettoyage données obsolètes

**Fonctionnalités** :
- Suppression notifications > 90 jours
- Suppression devices inactifs > 6 mois
- Suppression logs > 30 jours
- Nettoyage cache Redis expiré
- Suppression backups > 30 jours
- Archivage données historiques
- VACUUM PostgreSQL
- Rebuild index fragmentés

**Schedule** : Tous les dimanches à 3h du matin
**Cron** : `0 0 3 ? * SUN`
**Lock** : Oui (2 heures max)
**Timeout** : 2 heures

### 10. HealthCheckJob (Tous services)

**Description** : Monitoring santé infrastructure

**Fonctionnalités** :
- Vérification PostgreSQL (connectivité, taille, connexions)
- Vérification Redis (latence, clients)
- Vérification RabbitMQ (connexion)
- Test APIs externes
- Validation fraîcheur données
- Alertes si santé < 80%

**Schedule** : Toutes les 5 minutes
**Cron** : `0 */5 * * * ?`
**Lock** : Non (checks multiples OK)
**Timeout** : 1 minute

## Configuration Quartz.NET

### DataIngestor

```csharp
services.AddQuartz(q =>
{
    q.UseMicrosoftDependencyInjectionJobFactory();

    // GtfsSyncJob - Daily at 2 AM
    var gtfsJobKey = new JobKey("GtfsSyncJob");
    q.AddJob<GtfsSyncJob>(opts => opts.WithIdentity(gtfsJobKey));
    q.AddTrigger(opts => opts
        .ForJob(gtfsJobKey)
        .WithIdentity("GtfsSyncJob-trigger")
        .WithCronSchedule("0 0 2 * * ?")
        .WithDescription("Daily GTFS feed synchronization"));

    // NetexSyncJob - Daily at 3 AM
    var netexJobKey = new JobKey("NetexSyncJob");
    q.AddJob<NetexSyncJob>(opts => opts.WithIdentity(netexJobKey));
    q.AddTrigger(opts => opts
        .ForJob(netexJobKey)
        .WithIdentity("NetexSyncJob-trigger")
        .WithCronSchedule("0 0 3 * * ?")
        .WithDescription("Daily NeTEx synchronization"));

    // IrveUpdateJob - Daily at 5 AM
    var irveJobKey = new JobKey("IrveUpdateJob");
    q.AddJob<IrveUpdateJob>(opts => opts.WithIdentity(irveJobKey));
    q.AddTrigger(opts => opts
        .ForJob(irveJobKey)
        .WithIdentity("IrveUpdateJob-trigger")
        .WithCronSchedule("0 0 5 * * ?")
        .WithDescription("Daily IRVE update"));

    // PrixCarburantsUpdateJob - Daily at 6 AM
    var fuelJobKey = new JobKey("PrixCarburantsUpdateJob");
    q.AddJob<PrixCarburantsUpdateJob>(opts => opts.WithIdentity(fuelJobKey));
    q.AddTrigger(opts => opts
        .ForJob(fuelJobKey)
        .WithIdentity("PrixCarburantsUpdateJob-trigger")
        .WithCronSchedule("0 0 6 * * ?")
        .WithDescription("Daily fuel prices update"));
});
```

### RealtimeService

```csharp
services.AddQuartz(q =>
{
    q.UseMicrosoftDependencyInjectionJobFactory();

    // GtfsRealtimeSyncJob - Every 45 seconds
    var gtfsRtJobKey = new JobKey("GtfsRealtimeSyncJob");
    q.AddJob<GtfsRealtimeSyncJob>(opts => opts.WithIdentity(gtfsRtJobKey));
    q.AddTrigger(opts => opts
        .ForJob(gtfsRtJobKey)
        .WithIdentity("GtfsRealtimeSyncJob-trigger")
        .WithCronSchedule("0/45 * * * * ?")
        .WithDescription("GTFS-RT polling"));

    // SiriSyncJob - Every 60 seconds
    var siriJobKey = new JobKey("SiriSyncJob");
    q.AddJob<SiriSyncJob>(opts => opts.WithIdentity(siriJobKey));
    q.AddTrigger(opts => opts
        .ForJob(siriJobKey)
        .WithIdentity("SiriSyncJob-trigger")
        .WithCronSchedule("0 * * * * ?")
        .WithDescription("SIRI polling"));

    // GbfsSyncJob - Every 20 seconds
    var gbfsJobKey = new JobKey("GbfsSyncJob");
    q.AddJob<GbfsSyncJob>(opts => opts.WithIdentity(gbfsJobKey));
    q.AddTrigger(opts => opts
        .ForJob(gbfsJobKey)
        .WithIdentity("GbfsSyncJob-trigger")
        .WithCronSchedule("0/20 * * * * ?")
        .WithDescription("GBFS polling"));
});
```

### GeocodingService

```csharp
services.AddQuartz(q =>
{
    q.UseMicrosoftDependencyInjectionJobFactory();

    // OsmUpdateJob - Incremental daily at 4 AM
    var osmDailyJobKey = new JobKey("OsmUpdateJob-Daily");
    q.AddJob<OsmUpdateJob>(opts => opts.WithIdentity(osmDailyJobKey));
    q.AddTrigger(opts => opts
        .ForJob(osmDailyJobKey)
        .WithIdentity("OsmUpdateJob-Daily-trigger")
        .WithCronSchedule("0 0 4 * * ?")
        .WithDescription("Daily OSM incremental update"));

    // OsmUpdateJob - Full weekly on Sunday at 1 AM
    var osmWeeklyJobKey = new JobKey("OsmUpdateJob-Weekly");
    q.AddJob<OsmUpdateJob>(opts => opts.WithIdentity(osmWeeklyJobKey));
    q.AddTrigger(opts => opts
        .ForJob(osmWeeklyJobKey)
        .WithIdentity("OsmUpdateJob-Weekly-trigger")
        .WithCronSchedule("0 0 1 ? * SUN")
        .WithDescription("Weekly OSM full import"));
});
```

### Tous les Services (BuildingBlocks)

```csharp
services.AddQuartz(q =>
{
    // CleanupJob - Weekly on Sunday at 3 AM
    var cleanupJobKey = new JobKey("CleanupJob");
    q.AddJob<CleanupJob>(opts => opts.WithIdentity(cleanupJobKey));
    q.AddTrigger(opts => opts
        .ForJob(cleanupJobKey)
        .WithIdentity("CleanupJob-trigger")
        .WithCronSchedule("0 0 3 ? * SUN")
        .WithDescription("Weekly cleanup"));

    // HealthCheckJob - Every 5 minutes
    var healthJobKey = new JobKey("HealthCheckJob");
    q.AddJob<HealthCheckJob>(opts => opts.WithIdentity(healthJobKey));
    q.AddTrigger(opts => opts
        .ForJob(healthJobKey)
        .WithIdentity("HealthCheckJob-trigger")
        .WithCronSchedule("0 */5 * * * ?")
        .WithDescription("Health check"));
});
```

## Monitoring

### Métriques OpenTelemetry

Chaque job expose les métriques suivantes :

- `job.executions` : Nombre d'exécutions
- `job.failures` : Nombre d'échecs
- `job.duration` : Durée d'exécution (ms)
- `job.items_processed` : Nombre d'items traités
- `job.active` : Nombre de jobs actifs

### Dashboards Grafana

Créer un dashboard avec :

- Taux de succès par job (%)
- Durée moyenne d'exécution
- Nombre d'items traités
- Alertes actives
- Santé globale du système

## Alertes

### Seuils d'Alerte

- **GtfsSyncJob** : > 10% de feeds échouent
- **GtfsRealtimeSyncJob** : Feed inactif > 5 minutes
- **HealthCheckJob** : Santé globale < 80%
- **Tous jobs** : 3 échecs consécutifs

### Canaux d'Alerte

- Email (administrateurs)
- Slack (canal #alerts)
- PagerDuty (incidents critiques)

## Configuration par Environnement

### Development

```json
{
  "Quartz": {
    "Jobs": {
      "GtfsSyncJob": {
        "Enabled": true,
        "Schedule": "0 0 2 * * ?",
        "MaxParallelFeeds": 2
      }
    }
  }
}
```

### Production

```json
{
  "Quartz": {
    "Jobs": {
      "GtfsSyncJob": {
        "Enabled": true,
        "Schedule": "0 0 2 * * ?",
        "MaxParallelFeeds": 5,
        "FailureAlertThreshold": 10.0
      }
    }
  }
}
```

## Troubleshooting

Voir [RUNBOOKS.md](./RUNBOOKS.md) pour les procédures d'incident.
