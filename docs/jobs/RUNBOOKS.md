# Background Jobs Runbooks

## Table des Matières

1. [GtfsSyncJob Failures](#gtfssyncjob-failures)
2. [GtfsRealtimeSyncJob Issues](#gtfsrealtimesyncjob-issues)
3. [Database Connection Issues](#database-connection-issues)
4. [Redis Lock Issues](#redis-lock-issues)
5. [High Failure Rates](#high-failure-rates)
6. [Performance Degradation](#performance-degradation)
7. [Data Quality Issues](#data-quality-issues)

---

## GtfsSyncJob Failures

### Symptôme
- Job échoue avec erreurs de téléchargement, validation ou import
- > 10% des feeds échouent
- Alertes reçues via email/Slack

### Diagnostic

1. **Vérifier les logs**
   ```bash
   docker logs data-ingestor-api | grep "GtfsSyncJob"
   ```

2. **Vérifier les feeds individuels**
   ```sql
   SELECT id, name, status, failure_count, last_sync_at, error_message
   FROM gtfs_feeds
   WHERE status = 'error'
   ORDER BY updated_at DESC;
   ```

3. **Vérifier l'espace disque**
   ```bash
   df -h /tmp
   ```

### Résolution

#### Cas 1 : Feed spécifique échoue (URL invalide, serveur down)

```sql
-- Désactiver temporairement le feed problématique
UPDATE gtfs_feeds
SET auto_sync = false, status = 'disabled'
WHERE id = 'FEED_ID';
```

#### Cas 2 : Validation échoue

```bash
# Télécharger manuellement le feed
wget FEED_URL -O /tmp/test.zip

# Valider avec gtfstidy ou gtfs-validator
gtfstidy /tmp/test.zip

# Si feed invalide, contacter le producteur
```

#### Cas 3 : Erreur d'import PostgreSQL

```sql
-- Rollback transaction si bloquée
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE state = 'idle in transaction'
  AND query LIKE '%gtfs%';

-- Vérifier l'espace disque
SELECT pg_database_size('maas_db') / 1024 / 1024 as size_mb;

-- Vacuum si nécessaire
VACUUM FULL gtfs_stops;
```

#### Cas 4 : Trop de feeds échouent simultanément

```bash
# Vérifier connectivité internet
ping transport.data.gouv.fr

# Relancer le job manuellement
docker exec data-ingestor-api dotnet exec \
  --job GtfsSyncJob

# Si échec persiste, augmenter timeout
# Dans appsettings.json : "HttpClient:Timeout": "00:05:00"
```

### Prévention

- Monitoring uptime des sources GTFS
- Alertes sur échecs > 3 consécutifs
- Backup des feeds avant import

---

## GtfsRealtimeSyncJob Issues

### Symptôme
- Données temps réel obsolètes (> 2 minutes)
- Feeds GTFS-RT inactifs
- Erreurs Protocol Buffer parsing

### Diagnostic

```bash
# Vérifier dernière mise à jour Redis
redis-cli GET "gtfs-rt:feed-metadata:FEED_URL"

# Vérifier logs
docker logs realtime-service-api | grep "GtfsRealtimeSyncJob"
```

### Résolution

#### Cas 1 : Feed GTFS-RT inactif

```bash
# Tester manuellement le feed
curl -H "Authorization: Bearer API_KEY" GTFS_RT_URL -o test.pb

# Vérifier le Protocol Buffer
protoc --decode=FeedMessage gtfs-realtime.proto < test.pb
```

#### Cas 2 : Erreur parsing

```bash
# Vérifier version Protocol Buffer
# Comparer avec spec GTFS-RT

# Désactiver temporairement le feed
# Dans appsettings.json : "GtfsRealtime:Feeds" -> commentez le feed
```

#### Cas 3 : Redis saturé

```bash
# Vérifier mémoire Redis
redis-cli INFO memory

# Vérifier nombre de clés
redis-cli DBSIZE

# Nettoyer manuellement si nécessaire
redis-cli --scan --pattern "gtfs-rt:*" | head -1000 | xargs redis-cli DEL
```

### Prévention

- Monitoring latence feeds GTFS-RT
- TTL approprié dans Redis (90s)
- Fallback sur données théoriques

---

## Database Connection Issues

### Symptôme
- Jobs échouent avec "Connection timeout"
- "Too many connections" errors

### Diagnostic

```sql
-- Vérifier connexions actives
SELECT count(*), state, application_name
FROM pg_stat_activity
GROUP BY state, application_name;

-- Vérifier connexions max
SHOW max_connections;
```

### Résolution

#### Cas 1 : Trop de connexions

```sql
-- Terminer connexions idle
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE state = 'idle'
  AND state_change < NOW() - INTERVAL '10 minutes';

-- Augmenter max_connections (puis redémarrer)
ALTER SYSTEM SET max_connections = 200;
-- sudo systemctl restart postgresql
```

#### Cas 2 : Connection pool épuisé

```json
// Dans appsettings.json
{
  "ConnectionStrings": {
    "DataIngestorDb": "Host=...;MaxPoolSize=50;MinPoolSize=10"
  }
}
```

#### Cas 3 : Deadlock

```sql
-- Vérifier deadlocks
SELECT * FROM pg_stat_database_conflicts;

-- Logs deadlocks
-- Dans postgresql.conf : deadlock_timeout = 1s, log_lock_waits = on
```

### Prévention

- Connection pooling approprié
- Timeouts courts (30s max)
- Monitoring connexions actives

---

## Redis Lock Issues

### Symptôme
- Jobs ne démarrent pas : "Could not acquire lock"
- Lock jamais releasé

### Diagnostic

```bash
# Vérifier locks actifs
redis-cli KEYS "lock:*"

# Vérifier TTL
redis-cli TTL "lock:job:GtfsSyncJob"
```

### Résolution

#### Cas 1 : Lock bloqué (job crashé)

```bash
# Forcer la suppression du lock
redis-cli DEL "lock:job:GtfsSyncJob"

# Relancer le job
```

#### Cas 2 : Lock expiré trop rapidement

```csharp
// Augmenter LockExpiryTime dans le job
protected override TimeSpan LockExpiryTime => TimeSpan.FromHours(4);
```

### Prévention

- TTL approprié pour chaque job
- Auto-release dans finally block
- Monitoring locks orphelins

---

## High Failure Rates

### Symptôme
- > 10% des jobs échouent
- Alertes multiples reçues

### Diagnostic

```bash
# Vérifier métriques Grafana
# Dashboard: Jobs > Failure Rate

# Logs agrégés
docker logs --tail 1000 data-ingestor-api | grep "ERROR"
```

### Résolution

#### Cas 1 : Problème réseau

```bash
# Vérifier DNS
nslookup transport.data.gouv.fr

# Vérifier firewall
sudo iptables -L

# Tester connectivité
curl -I https://transport.data.gouv.fr
```

#### Cas 2 : Ressources insuffisantes

```bash
# Vérifier CPU/RAM
docker stats

# Augmenter limites si nécessaire
docker update --cpus=4 --memory=8g data-ingestor-api
```

#### Cas 3 : Dépendances externes down

```bash
# Vérifier status pages
# - transport.data.gouv.fr
# - data.gouv.fr

# Désactiver temporairement jobs concernés
# Attendre rétablissement service
```

### Prévention

- Circuit breaker pour APIs externes
- Retry avec backoff exponentiel
- Monitoring uptime dépendances

---

## Performance Degradation

### Symptôme
- Jobs prennent > 2x le temps normal
- Timeout fréquents

### Diagnostic

```sql
-- Queries lentes
SELECT query, mean_exec_time, calls
FROM pg_stat_statements
ORDER BY mean_exec_time DESC
LIMIT 20;

-- Index manquants
SELECT schemaname, tablename, attname
FROM pg_stats
WHERE correlation < 0.5
  AND schemaname = 'public';
```

### Résolution

#### Cas 1 : Tables fragmentées

```sql
-- Vacuum et rebuild
VACUUM FULL ANALYZE gtfs_stops;
REINDEX TABLE gtfs_stops;
```

#### Cas 2 : Index manquants

```sql
-- Ajouter index si nécessaire
CREATE INDEX CONCURRENTLY idx_gtfs_stops_geom
ON gtfs_stops USING GIST (location);
```

#### Cas 3 : Queries non optimisées

```sql
-- Analyser plan de requête
EXPLAIN ANALYZE SELECT ... ;

-- Optimiser query ou ajouter index
```

### Prévention

- Monitoring query performance
- Auto-vacuum configuré
- Index appropriés

---

## Data Quality Issues

### Symptôme
- Données incohérentes
- Validation warnings
- Coordonnées invalides

### Diagnostic

```sql
-- Vérifier qualité GTFS
SELECT
  feed_id,
  COUNT(*) FILTER (WHERE latitude IS NULL) as missing_coords,
  COUNT(*) FILTER (WHERE latitude < -90 OR latitude > 90) as invalid_lat
FROM gtfs_stops
GROUP BY feed_id;
```

### Résolution

#### Cas 1 : Coordonnées invalides

```sql
-- Identifier stops problématiques
SELECT stop_id, stop_name, latitude, longitude
FROM gtfs_stops
WHERE latitude NOT BETWEEN 41 AND 52
   OR longitude NOT BETWEEN -5.5 AND 10;

-- Corriger manuellement ou contacter producteur
```

#### Cas 2 : Références cassées

```sql
-- Trouver trips sans stop_times
SELECT t.trip_id, t.route_id
FROM gtfs_trips t
LEFT JOIN gtfs_stop_times st ON t.trip_id = st.trip_id
WHERE st.trip_id IS NULL;

-- Supprimer trips orphelins
DELETE FROM gtfs_trips
WHERE trip_id IN (SELECT ...) ;
```

#### Cas 3 : Feed corrompu

```bash
# Forcer re-téléchargement
DELETE FROM gtfs_feeds WHERE id = 'FEED_ID';

# Relancer GtfsSyncJob
# Le feed sera re-découvert et re-importé
```

### Prévention

- Validation stricte avant import
- Quality score > 80
- Monitoring anomalies données

---

## Contacts d'Escalade

### Niveau 1 : DevOps
- Email: devops@maas-platform.fr
- Slack: #devops

### Niveau 2 : Backend Lead
- Email: backend-lead@maas-platform.fr
- Téléphone: +33 6 XX XX XX XX

### Niveau 3 : CTO
- Email: cto@maas-platform.fr
- Téléphone: +33 6 YY YY YY YY

### Partenaires Externes

**transport.data.gouv.fr**
- Support: support@transport.data.gouv.fr
- Status: https://status.transport.data.gouv.fr

**Île-de-France Mobilités (PRIM)**
- Support: prim@iledefrance-mobilites.fr
- Documentation: https://prim.iledefrance-mobilites.fr/

---

## Commandes Utiles

### Quartz.NET

```bash
# Lister tous les jobs
docker exec api dotnet exec --list-jobs

# Trigger job manuellement
docker exec api dotnet exec --job GtfsSyncJob --force

# Pause job
docker exec api dotnet exec --pause-job GtfsSyncJob

# Resume job
docker exec api dotnet exec --resume-job GtfsSyncJob
```

### PostgreSQL

```sql
-- Voir jobs en cours
SELECT * FROM quartz.qrtz_fired_triggers;

-- Historique jobs
SELECT * FROM quartz.qrtz_job_details ORDER BY updated_at DESC;
```

### Redis

```bash
# Monitoring
redis-cli MONITOR

# Stats
redis-cli INFO stats

# Slow log
redis-cli SLOWLOG GET 10
```

### Logs

```bash
# Tail logs en temps réel
docker logs -f data-ingestor-api

# Logs spécifiques à un job
docker logs data-ingestor-api | grep "GtfsSyncJob"

# Logs erreurs uniquement
docker logs data-ingestor-api 2>&1 | grep "ERROR"
```
