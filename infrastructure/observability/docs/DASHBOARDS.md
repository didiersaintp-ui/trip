# MaaS Grafana Dashboards Guide

## Overview

This document describes the Grafana dashboards available for monitoring the MaaS platform and how to use them effectively.

## Dashboard Access

- **URL**: https://grafana.maas.local (or http://localhost:3000 for local)
- **Default Credentials**: admin / changeme123!
- **Folder**: MaaS

## Available Dashboards

### 1. MaaS Platform Overview

**UID**: `maas-overview`
**Purpose**: High-level health check of the entire platform

**Key Metrics:**

- Request rate across all services
- Global error rate
- Service availability status
- P95 latency
- Total services up/down

**When to Use:**

- First dashboard to check during incidents
- Daily health check
- Stakeholder demos

**Panels:**

1. **Request Rate by Service** (Time Series)
   - Shows traffic distribution
   - Identifies traffic spikes or drops

2. **Success Rate by Service** (Gauge)
   - Target: > 99.9%
   - Green: > 99%, Yellow: 95-99%, Red: < 95%

3. **Latency P95 by Service** (Time Series)
   - Target: < 500ms
   - Shows performance trends

4. **Service Availability** (Time Series)
   - Binary up/down status
   - Shows service outages

**Quick Actions:**

```
Click on service name → Drilldown to service details
Click on time range → Zoom to specific period
```

---

### 2. MaaS Microservices Details

**UID**: `maas-microservices`
**Purpose**: Deep dive into individual service performance

**Variables:**

- `$service` - Select specific service to analyze

**Key Metrics (RED Method):**

#### Rate
- Request rate by method and status
- Traffic patterns over time

#### Errors
- Error rate by endpoint
- Error distribution

#### Duration
- P50, P95, P99 latency percentiles
- Latency heatmap

**Resource Metrics (USE Method):**

#### Utilization
- CPU usage by pod
- Memory usage by pod

#### Saturation
- Queue depths
- Thread pool utilization

#### Errors
- Application errors
- System errors

**When to Use:**

- Investigating performance issues
- Analyzing specific service behavior
- Capacity planning

**Example Queries:**

```promql
# Request rate for BookingService
sum(rate(http_requests_total{service="bookingservice"}[5m])) by (method)

# Error rate
sum(rate(http_requests_total{service="bookingservice",status=~"5.."}[5m]))
/
sum(rate(http_requests_total{service="bookingservice"}[5m]))

# P95 latency
histogram_quantile(0.95,
  sum(rate(http_request_duration_seconds_bucket{service="bookingservice"}[5m])) by (le)
)
```

---

### 3. MaaS Database Monitoring (PostgreSQL)

**UID**: `maas-databases`
**Purpose**: Monitor database health and performance

**Key Metrics:**

1. **Active Connections**
   - Current connections by database
   - Trend over time
   - Alert threshold: > 80% of max

2. **Cache Hit Ratio**
   - Target: > 90%
   - Indicates memory effectiveness
   - Low ratio suggests need for more memory or better indexes

3. **Transaction Rate**
   - Commits vs Rollbacks
   - High rollback rate indicates issues

4. **Query Rate**
   - Queries per second
   - Useful for capacity planning

5. **Deadlocks**
   - Should be near zero
   - Indicates locking issues

6. **Longest Running Query**
   - Alert if > 60s
   - Indicates slow query issues

**Common Issues:**

- **High connections**: Check for connection leaks
- **Low cache hit ratio**: Add memory or optimize queries
- **High deadlocks**: Review transaction logic
- **Slow queries**: Add indexes or optimize

**Useful Queries:**

```sql
-- Top 10 slowest queries
SELECT query, calls, mean_exec_time, max_exec_time
FROM pg_stat_statements
ORDER BY mean_exec_time DESC
LIMIT 10;

-- Lock information
SELECT * FROM pg_locks WHERE NOT granted;

-- Current running queries
SELECT pid, age(clock_timestamp(), query_start), usename, query
FROM pg_stat_activity
WHERE query != '<IDLE>' AND query NOT ILIKE '%pg_stat_activity%'
ORDER BY query_start desc;
```

---

### 4. MaaS Redis Monitoring

**UID**: `maas-redis`
**Purpose**: Monitor cache performance

**Key Metrics:**

1. **Memory Utilization** (Gauge)
   - Target: < 70%
   - Warning: > 90%

2. **Hit Rate** (Gauge)
   - Target: > 95%
   - Low hit rate means cache isn't effective

3. **Command Rate**
   - Commands per second
   - Shows cache usage

4. **Connected Clients**
   - Number of active connections
   - Sudden changes indicate issues

5. **Key Evictions**
   - Should be low
   - High evictions mean memory pressure

6. **Memory Fragmentation**
   - Target: 1.0 - 1.5
   - > 1.5 suggests restart needed

**Optimization Tips:**

- High evictions → Increase memory
- Low hit rate → Review cache strategy
- High fragmentation → Restart Redis
- Many clients → Check for connection leaks

---

### 5. MaaS RabbitMQ Monitoring

**UID**: `maas-rabbitmq`
**Purpose**: Monitor message queues

**Key Metrics:**

1. **Messages in Queues**
   - Per-queue message count
   - Growing queues indicate consumer issues

2. **Message Rate**
   - Published vs Delivered
   - Should be balanced

3. **Queue Consumers**
   - Number of active consumers per queue
   - Zero consumers is critical

4. **Memory Utilization**
   - Target: < 70%
   - Warning: > 90%

5. **Connections**
   - Active connections to RabbitMQ
   - Sudden changes indicate issues

6. **Unacknowledged Messages**
   - Messages being processed
   - High values indicate slow processing

**Common Issues:**

- **Growing queues**: Scale consumers or optimize processing
- **No consumers**: Consumer service is down
- **High unacked messages**: Consumers are slow
- **High memory**: Increase limits or purge old messages

---

### 6. MaaS API Performance

**UID**: `maas-api-performance`
**Purpose**: Analyze API endpoint performance

**Variables:**

- `$service` - Select service to analyze

**Key Metrics:**

1. **Latency by Endpoint**
   - P50, P95, P99 for each endpoint
   - Identify slow endpoints

2. **Throughput by Endpoint**
   - Requests per second per endpoint
   - Most used endpoints

3. **Error Rate by Endpoint**
   - Which endpoints have most errors

4. **Response Status Codes**
   - Distribution of 2xx, 4xx, 5xx
   - Identify error patterns

5. **Request Size**
   - Payload sizes by endpoint
   - Large payloads may cause issues

**Analysis Examples:**

**Slow Endpoint:**
```
Endpoint: POST /api/bookings/search
P95 Latency: 3.2s (Target: < 500ms)

Actions:
1. Check database query performance
2. Review external API calls
3. Add caching
4. Optimize algorithm
```

**High Error Rate:**
```
Endpoint: POST /api/payments/process
Error Rate: 8% (Target: < 1%)

Actions:
1. Check payment gateway status
2. Review error logs
3. Verify credentials
4. Check timeout settings
```

---

### 7. MaaS Business Metrics

**UID**: `maas-business-metrics`
**Purpose**: Monitor business KPIs

**Key Metrics:**

1. **Booking Creation Rate**
   - Bookings per second
   - Target: > 0.1/s
   - Green: > 0.5, Yellow: 0.1-0.5, Red: < 0.1

2. **Booking Success Rate**
   - Percentage of successful bookings
   - Target: > 95%

3. **Payment Processing Rate**
   - Payments per second

4. **Payment Success Rate**
   - Target: > 98%
   - Critical business metric

5. **Payment Volume by Currency**
   - Revenue tracking
   - Currency distribution

6. **Notifications Sent by Channel**
   - Email, SMS, Push
   - Delivery success

7. **Route Search Rate**
   - Searches per second
   - User engagement metric

8. **Route Search Latency**
   - P95 search latency
   - User experience metric

9. **Realtime Updates**
   - Updates per second by type
   - System activity

**Business Alerts:**

- Booking rate drops → Marketing issue or outage
- Payment failures increase → Payment gateway issue
- Low notification delivery → Email/SMS provider issue

---

### 8. MaaS Service Level Objectives (SLO)

**UID**: `maas-slo`
**Purpose**: Track SLO compliance and error budgets

**Key Metrics:**

1. **Availability SLO (30d)** (Gauge)
   - Target: 99.9%
   - Current availability over 30 days

2. **Error Budget Remaining** (Gauge)
   - Percentage of error budget left
   - Green: > 50%, Yellow: 20-50%, Red: < 20%

3. **Latency SLO**
   - Target: P95 < 500ms
   - Pass/Fail indicator

4. **Availability by Service (30 days)** (Time Series)
   - Per-service availability
   - Identify problematic services

5. **Error Budget Consumption** (Time Series)
   - How fast error budget is being used
   - Predict when it will run out

6. **Request Success SLI (5m)**
   - Real-time success rate
   - Leading indicator

7. **Fast Response SLI** (Time Series)
   - Percentage of requests < 500ms
   - User experience metric

**Error Budget Policy:**

```
Error Budget > 50%: Normal operations
  - Deploy anytime
  - Experiment freely
  - Focus on features

Error Budget 20-50%: Caution
  - Reduce deployment frequency
  - Focus on reliability
  - Review recent changes

Error Budget < 20%: Feature Freeze
  - Stop new deployments
  - Focus only on reliability
  - Emergency fixes only

Error Budget Exhausted: Critical
  - Incident response mode
  - No new features
  - Post-mortem required
```

**Calculations:**

```
Availability = (Total Requests - Failed Requests) / Total Requests

Error Budget = 1 - Availability Target
             = 1 - 0.999 = 0.001 (0.1%)

Error Budget Remaining = (Error Budget - Actual Errors) / Error Budget
```

---

## Dashboard Management

### Importing Dashboards

```bash
# Via UI
1. Login to Grafana
2. Click "+" → Import
3. Upload JSON file or paste JSON

# Via ConfigMap
kubectl create configmap grafana-dashboards \
  --from-file=grafana/dashboards/ \
  -n monitoring
```

### Exporting Dashboards

```bash
# Via UI
1. Open dashboard
2. Click "Share" → Export → Save to file

# Via API
curl -H "Authorization: Bearer $API_KEY" \
  http://grafana:3000/api/dashboards/uid/maas-overview \
  | jq .dashboard > overview.json
```

### Creating Custom Dashboards

1. **Plan Your Dashboard**
   - Define purpose
   - Identify key metrics
   - Choose visualization types

2. **Add Panels**
   - Use templates (Time Series, Gauge, Stat)
   - Write PromQL queries
   - Configure thresholds

3. **Configure Variables**
   ```
   Name: service
   Type: Query
   Data source: Prometheus
   Query: label_values(http_requests_total, service)
   ```

4. **Set Refresh Rate**
   - Real-time: 5s-10s
   - Monitoring: 30s-1m
   - Historical: 5m-1h

5. **Add Annotations**
   - Deployment events
   - Incidents
   - Maintenance windows

### Best Practices

1. **Use Templates**
   - Variables for filtering
   - Reusable across services

2. **Consistent Layout**
   - Most important metrics at top
   - Related metrics grouped
   - Logical flow

3. **Color Coding**
   - Green: Good
   - Yellow: Warning
   - Red: Critical

4. **Thresholds**
   - Based on SLOs
   - Documented in alerts

5. **Performance**
   - Limit time range for expensive queries
   - Use recording rules
   - Cache results

## Dashboard Shortcuts

```
Keyboard Shortcuts:
- d + k: Dashboard shortcuts
- d + s: Dashboard settings
- t + z: Zoom out time range
- Ctrl + S: Save dashboard
- Escape: Exit fullscreen

Time Ranges:
- Last 5 minutes: Quick check
- Last 1 hour: Recent issues
- Last 24 hours: Daily review
- Last 7 days: Weekly trends
- Last 30 days: Monthly analysis
```

## Troubleshooting Dashboards

### Panel Shows "No Data"

1. Check datasource connection
2. Verify query syntax
3. Check time range
4. Verify labels exist

### Panel Loads Slowly

1. Reduce time range
2. Increase step interval
3. Use recording rules
4. Optimize query

### Wrong Data Displayed

1. Check label selectors
2. Verify metric names
3. Review aggregation functions
4. Check for label mismatches

## Resources

- [Grafana Documentation](https://grafana.com/docs/)
- [PromQL Guide](https://prometheus.io/docs/prometheus/latest/querying/basics/)
- [Dashboard Best Practices](https://grafana.com/docs/grafana/latest/best-practices/)
