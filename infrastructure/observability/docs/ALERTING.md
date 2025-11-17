# MaaS Platform Alerting Guide

## Overview

This document describes the alerting strategy for the MaaS platform, including alert definitions, routing, and response procedures.

## Alert Severity Levels

### Critical

- **Impact**: Service degradation or outage
- **Response Time**: Immediate (< 15 minutes)
- **Notification**: PagerDuty + Slack + Email
- **Examples**: Service down, high error rate, SLO violation

### Warning

- **Impact**: Potential future issues
- **Response Time**: Within business hours (< 4 hours)
- **Notification**: Slack + Email
- **Examples**: High resource usage, elevated latency, queue backlog

### Info

- **Impact**: Informational
- **Response Time**: No immediate action required
- **Notification**: Email only
- **Examples**: Deployment notifications, configuration changes

## Alert Categories

### 1. Availability Alerts

#### ServiceDown

```yaml
Alert: ServiceDown
Severity: Critical
Description: A microservice is not responding
Threshold: Service unavailable for 2+ minutes
Action: Investigate service logs, check pod status, verify dependencies
```

#### HighErrorRate

```yaml
Alert: HighErrorRate
Severity: Critical
Description: Service error rate exceeds 5%
Threshold: Error rate > 5% for 5 minutes
Action: Check application logs, investigate recent deployments, review error patterns
```

### 2. Performance Alerts

#### HighAPILatency

```yaml
Alert: HighAPILatency
Severity: Warning
Description: API response time is slow
Threshold: P95 latency > 1s for 10 minutes
Action: Check database performance, review slow queries, analyze traffic patterns
```

#### CriticalAPILatency

```yaml
Alert: CriticalAPILatency
Severity: Critical
Description: API response time is critically slow
Threshold: P95 latency > 3s for 5 minutes
Action: Immediate investigation, consider scaling, check for database issues
```

### 3. Resource Alerts

#### HighMemoryUsage

```yaml
Alert: HighMemoryUsage
Severity: Warning
Description: Container memory usage is high
Threshold: Memory usage > 90% for 5 minutes
Action: Check for memory leaks, review recent changes, consider scaling
```

#### HighCPUUsage

```yaml
Alert: HighCPUUsage
Severity: Warning
Description: Container CPU usage is high
Threshold: CPU usage > 85% for 10 minutes
Action: Profile application, check for inefficient code, consider scaling
```

#### PodCrashLooping

```yaml
Alert: PodCrashLooping
Severity: Critical
Description: Pod is repeatedly crashing
Threshold: > 5 restarts in 15 minutes
Action: Check pod logs, investigate crash reason, review recent deployments
```

### 4. Database Alerts

#### PostgreSQLDown

```yaml
Alert: PostgreSQLDown
Severity: Critical
Description: PostgreSQL database is unreachable
Threshold: Database down for 2+ minutes
Action: Check database pod status, verify network connectivity, check master/replica status
```

#### PostgreSQLHighConnections

```yaml
Alert: PostgreSQLHighConnections
Severity: Warning
Description: Database connection pool is near capacity
Threshold: > 80% of max connections for 5 minutes
Action: Check for connection leaks, review slow queries, consider increasing limits
```

#### PostgreSQLSlowQueries

```yaml
Alert: PostgreSQLSlowQueries
Severity: Warning
Description: Database queries are slow
Threshold: Average query time > 60s for 5 minutes
Action: Identify slow queries, add indexes, optimize queries
```

### 5. Cache Alerts (Redis)

#### RedisDown

```yaml
Alert: RedisDown
Severity: Critical
Description: Redis is unreachable
Threshold: Redis down for 2+ minutes
Action: Check Redis pod, verify persistence, restore from backup if needed
```

#### RedisHighMemoryUsage

```yaml
Alert: RedisHighMemoryUsage
Severity: Warning
Description: Redis memory is nearly full
Threshold: Memory usage > 90% for 5 minutes
Action: Review eviction policy, check for memory leaks, consider increasing memory
```

#### RedisEvictedKeys

```yaml
Alert: RedisEvictedKeys
Severity: Warning
Description: Redis is evicting keys due to memory pressure
Threshold: > 100 evictions/sec for 5 minutes
Action: Increase memory allocation, review TTL policies, optimize cache usage
```

### 6. Message Queue Alerts (RabbitMQ)

#### RabbitMQDown

```yaml
Alert: RabbitMQDown
Severity: Critical
Description: RabbitMQ is unreachable
Threshold: RabbitMQ down for 2+ minutes
Action: Check RabbitMQ pod, verify cluster status, check disk space
```

#### RabbitMQHighQueueSize

```yaml
Alert: RabbitMQHighQueueSize
Severity: Warning
Description: Message queue is backing up
Threshold: > 10,000 messages in queue for 10 minutes
Action: Check consumer health, verify processing capacity, consider scaling consumers
```

#### RabbitMQNoConsumers

```yaml
Alert: RabbitMQNoConsumers
Severity: Critical
Description: Queue has messages but no consumers
Threshold: Messages > 0 and consumers = 0 for 5 minutes
Action: Check consumer pods, verify consumer registration, restart consumers if needed
```

### 7. Business Metrics Alerts

#### BookingFailureRateHigh

```yaml
Alert: BookingFailureRateHigh
Severity: Critical
Description: High rate of booking failures
Threshold: Failure rate > 10% for 5 minutes
Action: Check booking service logs, verify payment gateway, check inventory service
```

#### PaymentFailureRateHigh

```yaml
Alert: PaymentFailureRateHigh
Severity: Critical
Description: High rate of payment failures
Threshold: Failure rate > 5% for 5 minutes
Action: Check payment gateway status, verify credentials, check for API changes
```

#### LowBookingVolume

```yaml
Alert: LowBookingVolume
Severity: Warning
Description: Booking volume is unusually low
Threshold: < 0.1 bookings/sec for 30 minutes
Action: Check for service outages, verify frontend availability, review marketing campaigns
```

### 8. Infrastructure Alerts

#### KubernetesNodeNotReady

```yaml
Alert: KubernetesNodeNotReady
Severity: Critical
Description: Kubernetes node is not ready
Threshold: Node not ready for 5 minutes
Action: Check node logs, verify kubelet status, check resource availability
```

#### KubernetesPodNotReady

```yaml
Alert: KubernetesPodNotReady
Severity: Warning
Description: Pod is not in Running state
Threshold: Pod not ready for 10 minutes
Action: Check pod events, verify image availability, check resource limits
```

#### KubernetesPersistentVolumeFillingUp

```yaml
Alert: KubernetesPersistentVolumeFillingUp
Severity: Warning
Description: Persistent volume is nearly full
Threshold: Volume > 90% full for 5 minutes
Action: Clean up old data, increase volume size, implement data retention policy
```

### 9. SLO Alerts

#### SLOErrorBudgetExhausted

```yaml
Alert: SLOErrorBudgetExhausted
Severity: Critical
Description: Service has exhausted its error budget
Threshold: Error budget consumed for 1 hour
Action: Stop new deployments, focus on reliability, investigate root causes
```

#### SLOErrorBudgetBurning

```yaml
Alert: SLOErrorBudgetBurning
Severity: Warning
Description: Error budget is being consumed rapidly
Threshold: Burning at 10x rate for 15 minutes
Action: Monitor closely, prepare incident response, investigate potential issues
```

## Alert Routing

### Route Configuration

```yaml
# Critical Alerts
- Severity: Critical
  → PagerDuty (immediate page)
  → Slack #alerts-critical
  → Email to platform-team

# Warning Alerts
- Severity: Warning
  → Slack #alerts-warnings
  → Email to relevant team

# Category-Based Routing
- Database Alerts → #team-database
- Business Alerts → #team-business
- Infrastructure Alerts → #team-infrastructure
- SLO Alerts → #slo-alerts + PagerDuty
```

### Escalation Policy

1. **Level 1**: On-call engineer (immediate)
2. **Level 2**: Team lead (if no response in 15 min)
3. **Level 3**: Engineering manager (if no response in 30 min)
4. **Level 4**: VP Engineering (if no response in 1 hour)

## Alert Inhibition

Alerts are automatically suppressed in the following scenarios:

1. **ServiceDown** inhibits all alerts for that service
2. **KubernetesNodeNotReady** inhibits all pod alerts on that node
3. **Critical** severity inhibits **Warning** for the same alert

## Alert Configuration

### Adding a New Alert

1. Edit `prometheus/alerts.yml`:

```yaml
- alert: MyNewAlert
  expr: my_metric > threshold
  for: 5m
  labels:
    severity: warning
    category: performance
  annotations:
    summary: "Brief description"
    description: "Detailed description with context"
    runbook_url: "https://runbooks.maas.com/MyNewAlert"
```

2. Validate configuration:

```bash
promtool check rules prometheus/alerts.yml
```

3. Apply changes:

```bash
kubectl create configmap prometheus-config \
  --from-file=prometheus/alerts.yml \
  --dry-run=client -o yaml | kubectl apply -f -

# Reload Prometheus
kubectl exec -n monitoring prometheus-0 -- \
  curl -X POST http://localhost:9090/-/reload
```

### Testing Alerts

```bash
# Use the test script
./scripts/test-alerts.sh <alert-name>

# Or manually trigger via Prometheus
curl -X POST http://prometheus:9090/api/v1/admin/tsdb/delete_series \
  -d 'match[]=up{job="test"}'
```

## Notification Templates

### Slack Template

```
🔥 [CRITICAL] Service Down
────────────────────────
Service: bookingservice
Instance: bookingservice-7d8f9c-abc123
Duration: 5m23s

Description: Service bookingservice has been down for more than 2 minutes

Runbook: https://runbooks.maas.com/ServiceDown
Dashboard: https://grafana.maas.local/d/services
```

### Email Template

```
Subject: [MaaS Alert] High Error Rate - PaymentService

Alert: HighErrorRate
Severity: Critical
Service: paymentservice
Status: Firing

Current error rate: 12.3%
Threshold: 5%
Duration: 8 minutes

Description:
PaymentService has error rate above 5% (current: 12.3%)

Recommended Actions:
1. Check application logs for errors
2. Verify payment gateway connectivity
3. Review recent deployments
4. Check database performance

Runbook: https://runbooks.maas.com/HighErrorRate
Dashboard: https://grafana.maas.local/d/paymentservice
```

## Silence Management

### Creating a Silence

Via Alertmanager UI:
1. Navigate to http://alertmanager:9093
2. Click "Silences" → "New Silence"
3. Set matchers, duration, and comment

Via CLI:

```bash
amtool silence add \
  alertname=HighCPUUsage \
  service=bookingservice \
  --duration=2h \
  --comment="Scheduled maintenance"
```

### Best Practices for Silences

- Always add a descriptive comment
- Use shortest duration necessary
- Document in maintenance log
- Remove expired silences

## On-Call Procedures

### 1. Acknowledge Alert

- Acknowledge in PagerDuty within 5 minutes
- Post acknowledgment in Slack

### 2. Initial Assessment

- Check Grafana dashboards
- Review recent deployments
- Check related services

### 3. Mitigation

- Follow runbook procedures
- Implement temporary fixes if needed
- Escalate if unable to resolve

### 4. Communication

- Update Slack channel with status
- Notify stakeholders if customer-facing
- Create incident ticket

### 5. Resolution

- Confirm issue is resolved
- Update incident ticket
- Schedule post-mortem if needed

## Alert Tuning

### Reducing False Positives

1. Increase threshold or duration
2. Add additional conditions
3. Use rate of change instead of absolute values
4. Implement anomaly detection

### Handling Alert Fatigue

1. Review and remove noisy alerts
2. Adjust thresholds based on historical data
3. Group related alerts
4. Implement progressive escalation

## Metrics

Track these alerting metrics:

- **MTTA** (Mean Time to Acknowledge): < 5 minutes
- **MTTR** (Mean Time to Resolve): < 1 hour for critical
- **Alert Accuracy**: > 90% (true alerts / total alerts)
- **On-call Load**: < 5 pages per night

## Resources

- [Alerting Best Practices](https://prometheus.io/docs/practices/alerting/)
- [SRE Book - Monitoring](https://sre.google/sre-book/monitoring-distributed-systems/)
- [Alertmanager Configuration](https://prometheus.io/docs/alerting/latest/configuration/)
