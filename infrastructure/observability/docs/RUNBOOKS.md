# MaaS Platform Runbooks

## Overview

This document contains step-by-step procedures for responding to common incidents and alerts in the MaaS platform.

## General Incident Response

### Initial Response Checklist

1. ✅ Acknowledge the alert in PagerDuty
2. ✅ Post in #incidents Slack channel
3. ✅ Check Grafana overview dashboard
4. ✅ Review recent deployments
5. ✅ Follow specific runbook below

## Service Down

### ServiceDown

**Alert**: A microservice is not responding to health checks

**Impact**: Service unavailable to users

**Diagnosis Steps:**

1. Check pod status:
   ```bash
   kubectl get pods -n maas-services -l app=<service-name>
   kubectl describe pod <pod-name> -n maas-services
   ```

2. Check pod logs:
   ```bash
   kubectl logs -n maas-services <pod-name> --tail=100
   kubectl logs -n maas-services <pod-name> --previous  # if crashed
   ```

3. Check events:
   ```bash
   kubectl get events -n maas-services --sort-by='.lastTimestamp'
   ```

4. Check resource usage:
   ```bash
   kubectl top pod <pod-name> -n maas-services
   ```

**Common Causes:**

- **Image pull failure**: Check image registry, credentials
- **OOMKilled**: Increase memory limits
- **CrashLoopBackOff**: Check application logs for startup errors
- **Unschedulable**: Check node resources

**Resolution Steps:**

1. **If OOMKilled**:
   ```bash
   kubectl set resources deployment/<service-name> \
     --limits=memory=2Gi \
     --requests=memory=1Gi \
     -n maas-services
   ```

2. **If CrashLoopBackOff**:
   ```bash
   # Check logs for errors
   kubectl logs <pod-name> -n maas-services

   # Rollback if recent deployment
   kubectl rollout undo deployment/<service-name> -n maas-services
   ```

3. **If ImagePullBackOff**:
   ```bash
   # Check image exists
   kubectl describe pod <pod-name> -n maas-services | grep Image

   # Check image pull secrets
   kubectl get secrets -n maas-services
   ```

4. **Manual restart** (last resort):
   ```bash
   kubectl rollout restart deployment/<service-name> -n maas-services
   ```

**Verification:**

```bash
# Check pod is running
kubectl get pods -n maas-services -l app=<service-name>

# Test endpoint
curl http://<service-name>:8080/health

# Check metrics
curl http://<service-name>:8080/metrics
```

---

## High Error Rate

### HighErrorRate / ServiceHighErrorRate

**Alert**: Service error rate exceeds 5%

**Impact**: Users experiencing failures

**Diagnosis Steps:**

1. Check error distribution:
   ```promql
   sum(rate(http_requests_total{service="<service>",status=~"5.."}[5m])) by (endpoint, status)
   ```

2. Check application logs:
   ```bash
   kubectl logs -n maas-services -l app=<service-name> | grep ERROR | tail -50
   ```

3. Check dependencies:
   ```bash
   # Database
   kubectl get pods -n maas-services -l app=postgresql

   # Redis
   kubectl get pods -n maas-services -l app=redis

   # RabbitMQ
   kubectl get pods -n maas-services -l app=rabbitmq
   ```

**Common Causes:**

- Database connection failures
- External API timeouts
- Invalid configuration
- Resource exhaustion
- Recent deployment bug

**Resolution Steps:**

1. **If database related**:
   ```bash
   # Check database connectivity
   kubectl exec -it <service-pod> -n maas-services -- \
     pg_isready -h postgresql -p 5432

   # Check connection pool
   # Look for connection timeouts in logs
   ```

2. **If external API issue**:
   ```bash
   # Check circuit breaker status
   # Review timeout settings
   # Verify API credentials
   ```

3. **If recent deployment**:
   ```bash
   # Rollback to previous version
   kubectl rollout undo deployment/<service-name> -n maas-services

   # Monitor error rate
   watch -n 5 'kubectl logs <pod-name> -n maas-services | grep ERROR | wc -l'
   ```

4. **If configuration issue**:
   ```bash
   # Check ConfigMap
   kubectl get configmap <service-name>-config -n maas-services -o yaml

   # Verify secrets
   kubectl get secret <service-name>-secrets -n maas-services
   ```

**Verification:**

```promql
# Error rate should be < 1%
sum(rate(http_requests_total{service="<service>",status=~"5.."}[5m]))
/
sum(rate(http_requests_total{service="<service>"}[5m]))
```

---

## High Latency

### HighAPILatency / CriticalAPILatency

**Alert**: API response time is above threshold

**Impact**: Poor user experience, potential timeouts

**Diagnosis Steps:**

1. Check latency by endpoint:
   ```promql
   histogram_quantile(0.95,
     sum(rate(http_request_duration_seconds_bucket{service="<service>"}[5m])) by (endpoint, le)
   )
   ```

2. Check database query performance:
   ```sql
   -- Connect to PostgreSQL
   kubectl exec -it postgresql-0 -n maas-services -- psql

   -- Check slow queries
   SELECT query, calls, mean_exec_time, max_exec_time
   FROM pg_stat_statements
   ORDER BY mean_exec_time DESC
   LIMIT 10;
   ```

3. Check resource utilization:
   ```bash
   kubectl top pod -n maas-services -l app=<service-name>
   ```

**Common Causes:**

- Slow database queries
- N+1 query problem
- High CPU usage
- External API delays
- Cache misses

**Resolution Steps:**

1. **If database slow**:
   ```bash
   # Analyze slow queries
   # Add missing indexes
   # Optimize queries

   # Example: Create index
   kubectl exec -it postgresql-0 -n maas-services -- psql -c \
     "CREATE INDEX CONCURRENTLY idx_bookings_user_id ON bookings(user_id);"
   ```

2. **If cache related**:
   ```bash
   # Check Redis hit rate
   kubectl exec -it redis-0 -n maas-services -- redis-cli INFO stats | grep keyspace

   # Warm up cache
   # Increase cache TTL
   ```

3. **If CPU bound**:
   ```bash
   # Scale horizontally
   kubectl scale deployment/<service-name> --replicas=5 -n maas-services

   # Or increase resources
   kubectl set resources deployment/<service-name> \
     --limits=cpu=2000m \
     --requests=cpu=1000m \
     -n maas-services
   ```

4. **If external API**:
   ```bash
   # Implement caching
   # Use async processing
   # Add circuit breaker
   ```

**Verification:**

```promql
# P95 latency should be < 500ms
histogram_quantile(0.95,
  sum(rate(http_request_duration_seconds_bucket{service="<service>"}[5m])) by (le)
) < 0.5
```

---

## Database Issues

### PostgreSQLDown

**Alert**: PostgreSQL is not responding

**Impact**: All services unable to access database

**Diagnosis Steps:**

1. Check pod status:
   ```bash
   kubectl get pods -n maas-services -l app=postgresql
   kubectl describe pod postgresql-0 -n maas-services
   ```

2. Check logs:
   ```bash
   kubectl logs -n maas-services postgresql-0 --tail=100
   ```

3. Check PersistentVolume:
   ```bash
   kubectl get pvc -n maas-services | grep postgres
   ```

**Resolution Steps:**

1. **If pod is crashed**:
   ```bash
   # Check logs for crash reason
   kubectl logs postgresql-0 -n maas-services --previous

   # Delete pod to restart (StatefulSet will recreate)
   kubectl delete pod postgresql-0 -n maas-services
   ```

2. **If disk full**:
   ```bash
   # Check disk usage
   kubectl exec -it postgresql-0 -n maas-services -- df -h

   # Clean up old WAL files
   kubectl exec -it postgresql-0 -n maas-services -- \
     psql -c "SELECT pg_switch_wal();"

   # Expand PVC if needed
   kubectl patch pvc postgresql-data \
     -p '{"spec":{"resources":{"requests":{"storage":"200Gi"}}}}' \
     -n maas-services
   ```

3. **If replication issue**:
   ```bash
   # Check replication status
   kubectl exec -it postgresql-0 -n maas-services -- \
     psql -c "SELECT * FROM pg_stat_replication;"

   # Rebuild replica if needed
   ```

**Verification:**

```bash
# Test connection
kubectl exec -it postgresql-0 -n maas-services -- \
  pg_isready -U postgres

# Test query
kubectl exec -it postgresql-0 -n maas-services -- \
  psql -U postgres -c "SELECT 1;"
```

### PostgreSQLHighConnections

**Alert**: Database connection pool near capacity

**Impact**: New connections may be refused

**Diagnosis Steps:**

1. Check current connections:
   ```sql
   SELECT count(*), state, application_name
   FROM pg_stat_activity
   GROUP BY state, application_name
   ORDER BY count DESC;
   ```

2. Check for idle connections:
   ```sql
   SELECT count(*), state
   FROM pg_stat_activity
   WHERE state = 'idle'
   GROUP BY state;
   ```

**Resolution Steps:**

1. **Kill idle connections**:
   ```sql
   SELECT pg_terminate_backend(pid)
   FROM pg_stat_activity
   WHERE state = 'idle'
   AND state_change < NOW() - INTERVAL '10 minutes';
   ```

2. **Increase max_connections** (temporary):
   ```sql
   ALTER SYSTEM SET max_connections = 500;
   SELECT pg_reload_conf();
   ```

3. **Fix connection leaks** in application code

**Verification:**

```sql
SELECT count(*) as current_connections,
       (SELECT setting::int FROM pg_settings WHERE name='max_connections') as max_connections
FROM pg_stat_activity;
```

---

## Cache Issues

### RedisDown

**Alert**: Redis is not responding

**Impact**: Degraded performance, cache misses

**Resolution Steps:**

1. **Check pod**:
   ```bash
   kubectl get pods -n maas-services -l app=redis
   kubectl logs redis-0 -n maas-services
   ```

2. **Restart Redis**:
   ```bash
   kubectl delete pod redis-0 -n maas-services
   ```

3. **Verify persistence**:
   ```bash
   kubectl exec -it redis-0 -n maas-services -- redis-cli INFO persistence
   ```

### RedisHighMemoryUsage

**Alert**: Redis memory nearly full

**Resolution Steps:**

1. **Check memory usage**:
   ```bash
   kubectl exec -it redis-0 -n maas-services -- redis-cli INFO memory
   ```

2. **Flush least recently used keys**:
   ```bash
   kubectl exec -it redis-0 -n maas-services -- redis-cli --scan --pattern "temp:*" | \
     xargs kubectl exec -it redis-0 -n maas-services -- redis-cli DEL
   ```

3. **Increase memory limit**:
   ```bash
   kubectl set resources statefulset/redis \
     --limits=memory=4Gi \
     --requests=memory=2Gi \
     -n maas-services
   ```

---

## Message Queue Issues

### RabbitMQHighQueueSize

**Alert**: Message queue backing up

**Impact**: Message processing delays

**Resolution Steps:**

1. **Check queue stats**:
   ```bash
   kubectl exec -it rabbitmq-0 -n maas-services -- \
     rabbitmqctl list_queues name messages consumers
   ```

2. **Scale consumers**:
   ```bash
   kubectl scale deployment/<consumer-service> --replicas=10 -n maas-services
   ```

3. **Purge old messages** (if safe):
   ```bash
   kubectl exec -it rabbitmq-0 -n maas-services -- \
     rabbitmqctl purge_queue <queue-name>
   ```

---

## Kubernetes Issues

### KubernetesNodeNotReady

**Alert**: Node is not healthy

**Resolution Steps:**

1. **Check node status**:
   ```bash
   kubectl describe node <node-name>
   kubectl get node <node-name> -o yaml
   ```

2. **Cordon node** (prevent new pods):
   ```bash
   kubectl cordon <node-name>
   ```

3. **Drain node**:
   ```bash
   kubectl drain <node-name> --ignore-daemonsets --delete-emptydir-data
   ```

4. **Debug or replace node**

---

## Business Metrics Issues

### BookingFailureRateHigh

**Alert**: High rate of booking failures

**Resolution Steps:**

1. **Check booking service logs**:
   ```bash
   kubectl logs -n maas-services -l app=bookingservice | grep -i error
   ```

2. **Check payment gateway**:
   ```bash
   # Test payment gateway endpoint
   kubectl exec -it <booking-pod> -- curl https://payment-gateway.com/health
   ```

3. **Check inventory availability**:
   ```sql
   SELECT * FROM inventory WHERE available_seats < 0;
   ```

### PaymentFailureRateHigh

**Alert**: High rate of payment failures

**Resolution Steps:**

1. **Check payment provider status**: Visit status page
2. **Verify API credentials**: Check secrets
3. **Review error codes**: Identify pattern
4. **Enable fallback provider**: If available

---

## Post-Incident

### 1. Document Incident

Create incident report with:
- Timeline
- Root cause
- Impact
- Resolution steps
- Lessons learned

### 2. Update Runbooks

Add new scenarios encountered

### 3. Implement Preventions

- Add monitoring
- Improve automation
- Update documentation

### 4. Schedule Post-Mortem

For major incidents (P0/P1)

## Emergency Contacts

- **On-Call Engineer**: Check PagerDuty
- **Database Team**: #team-database
- **Infrastructure Team**: #team-infrastructure
- **VP Engineering**: emergency-contact@maas.com
