# MaaS Platform Monitoring Guide

## Overview

This document provides comprehensive guidance on monitoring the MaaS (Mobility as a Service) platform. Our observability stack is built on the three pillars: **Metrics**, **Logs**, and **Traces**.

## Architecture

### Components

1. **Prometheus** - Metrics collection and storage
2. **Grafana** - Visualization and dashboards
3. **Loki** - Log aggregation
4. **Promtail** - Log collection agent
5. **Jaeger** - Distributed tracing
6. **Alertmanager** - Alert routing and management
7. **Node Exporter** - System metrics
8. **cAdvisor** - Container metrics

### Data Flow

```
Microservices → Prometheus (metrics) → Grafana (visualization)
              ↓
              Alertmanager (alerts) → Email/Slack/PagerDuty

Microservices → Promtail (logs) → Loki → Grafana

Microservices → Jaeger Collector (traces) → Jaeger Query → Grafana
```

## Installation

### Prerequisites

- Kubernetes cluster (1.20+)
- kubectl configured
- Helm 3+ (optional)
- Persistent storage configured
- At least 16GB RAM and 4 CPU cores available

### Quick Start

```bash
# Create monitoring namespace
kubectl create namespace monitoring

# Create maas-services namespace
kubectl create namespace maas-services

# Deploy the monitoring stack
cd infrastructure/observability
./scripts/setup-monitoring.sh
```

### Manual Installation

#### 1. Prometheus

```bash
# Create ConfigMaps
kubectl create configmap prometheus-config \
  --from-file=prometheus/prometheus.yml \
  --from-file=prometheus/alerts.yml \
  --from-file=prometheus/recording-rules.yml \
  -n monitoring

# Apply RBAC
kubectl apply -f prometheus/prometheus-rbac.yaml

# Deploy Prometheus
kubectl apply -f prometheus/prometheus-deployment.yaml
kubectl apply -f prometheus/prometheus-service.yaml
```

#### 2. Grafana

```bash
# Create datasources ConfigMap
kubectl create configmap grafana-datasources \
  --from-file=grafana/datasources/datasources.yaml \
  -n monitoring

# Create dashboards ConfigMap
kubectl create configmap grafana-dashboards \
  --from-file=grafana/dashboards/ \
  -n monitoring

# Deploy Grafana
kubectl apply -f grafana/grafana-deployment.yaml
kubectl apply -f grafana/grafana-service.yaml
```

#### 3. Loki & Promtail

```bash
# Create Loki ConfigMap
kubectl create configmap loki-config \
  --from-file=loki/loki-config.yaml \
  -n monitoring

# Deploy Loki
kubectl apply -f loki/loki-deployment.yaml

# Create Promtail ConfigMap
kubectl create configmap promtail-config \
  --from-file=loki/promtail-config.yaml \
  -n monitoring

# Deploy Promtail
kubectl apply -f loki/promtail-daemonset.yaml
```

#### 4. Jaeger

```bash
# Deploy Jaeger
kubectl apply -f jaeger/jaeger-all-in-one.yaml
kubectl apply -f jaeger/jaeger-service.yaml
kubectl apply -f jaeger/jaeger-ingress.yaml
```

#### 5. Alertmanager

```bash
# Create secrets (update values first!)
kubectl apply -f alertmanager/alertmanager-deployment.yaml

# Create ConfigMap
kubectl create configmap alertmanager-config \
  --from-file=alertmanager/alertmanager.yml \
  -n monitoring
```

#### 6. Node Exporter & cAdvisor

```bash
kubectl apply -f node-exporter-daemonset.yaml
kubectl apply -f cadvisor-daemonset.yaml
```

#### 7. ServiceMonitors (if using Prometheus Operator)

```bash
kubectl apply -f servicemonitors/maas-services-servicemonitor.yaml
kubectl apply -f servicemonitors/infrastructure-servicemonitor.yaml
```

## Access URLs

### Local Development (Port-Forward)

```bash
# Grafana
kubectl port-forward -n monitoring svc/grafana 3000:3000
# Access: http://localhost:3000
# Default credentials: admin / changeme123!

# Prometheus
kubectl port-forward -n monitoring svc/prometheus 9090:9090
# Access: http://localhost:9090

# Jaeger
kubectl port-forward -n monitoring svc/jaeger-query 16686:16686
# Access: http://localhost:16686

# Alertmanager
kubectl port-forward -n monitoring svc/alertmanager 9093:9093
# Access: http://localhost:9093
```

### Production (NodePort)

- Grafana: `http://<node-ip>:30300`
- Prometheus: `http://<node-ip>:30090`
- Jaeger: `http://<node-ip>:30686`
- Alertmanager: `http://<node-ip>:30093`

### Production (Ingress)

Configure DNS and SSL certificates for:
- `grafana.maas.local`
- `jaeger.maas.local`

## Monitoring Methodologies

### RED Method (for Services)

For each microservice, we monitor:

1. **Rate** - Requests per second
2. **Errors** - Error rate
3. **Duration** - Request latency (p50, p95, p99)

**Prometheus Queries:**

```promql
# Rate
sum(rate(http_requests_total{service="bookingservice"}[5m])) by (method)

# Errors
sum(rate(http_requests_total{service="bookingservice",status=~"5.."}[5m]))
/
sum(rate(http_requests_total{service="bookingservice"}[5m]))

# Duration
histogram_quantile(0.95,
  sum(rate(http_request_duration_seconds_bucket{service="bookingservice"}[5m])) by (le)
)
```

### USE Method (for Resources)

For infrastructure resources, we monitor:

1. **Utilization** - Percentage of resource in use
2. **Saturation** - Amount of queued work
3. **Errors** - Error count

**Prometheus Queries:**

```promql
# CPU Utilization
1 - avg(rate(node_cpu_seconds_total{mode="idle"}[5m])) by (instance)

# Memory Utilization
1 - (node_memory_MemAvailable_bytes / node_memory_MemTotal_bytes)

# Disk Utilization
1 - (node_filesystem_avail_bytes{mountpoint="/"} / node_filesystem_size_bytes{mountpoint="/"})
```

## Service Instrumentation

### .NET Services with OpenTelemetry

Add OpenTelemetry packages:

```xml
<PackageReference Include="OpenTelemetry" Version="1.6.0" />
<PackageReference Include="OpenTelemetry.Exporter.Prometheus.AspNetCore" Version="1.6.0" />
<PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.6.0" />
<PackageReference Include="OpenTelemetry.Instrumentation.Http" Version="1.6.0" />
<PackageReference Include="OpenTelemetry.Instrumentation.SqlClient" Version="1.6.0" />
<PackageReference Include="OpenTelemetry.Exporter.Jaeger" Version="1.6.0" />
```

Configure in `Program.cs`:

```csharp
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddPrometheusExporter()
            .AddMeter("System.Net.Http")
            .AddMeter("Microsoft.AspNetCore.Hosting")
            .AddMeter("Microsoft.AspNetCore.Server.Kestrel")
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();
    })
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSqlClientInstrumentation()
            .AddJaegerExporter(options =>
            {
                options.AgentHost = "jaeger-collector";
                options.AgentPort = 6831;
            });
    });

app.UseOpenTelemetryPrometheusScrapingEndpoint();
```

### Custom Metrics

```csharp
using System.Diagnostics.Metrics;

public class BookingService
{
    private static readonly Meter Meter = new("BookingService");
    private static readonly Counter<long> BookingsCreated =
        Meter.CreateCounter<long>("booking_created_total");
    private static readonly Counter<long> BookingsFailed =
        Meter.CreateCounter<long>("booking_failed_total");
    private static readonly Histogram<double> BookingDuration =
        Meter.CreateHistogram<double>("booking_duration_seconds");

    public async Task CreateBooking()
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            // ... booking logic
            BookingsCreated.Add(1);
        }
        catch
        {
            BookingsFailed.Add(1);
            throw;
        }
        finally
        {
            BookingDuration.Record(stopwatch.Elapsed.TotalSeconds);
        }
    }
}
```

## Query Examples

### Top 10 Endpoints by Request Rate

```promql
topk(10, sum(rate(http_requests_total[5m])) by (endpoint))
```

### Services with High Error Rate

```promql
sum(rate(http_requests_total{status=~"5.."}[5m])) by (service)
/
sum(rate(http_requests_total[5m])) by (service) > 0.01
```

### Memory Usage per Pod

```promql
sum(container_memory_working_set_bytes{pod=~".*service.*"}) by (pod)
```

### Request Latency Heatmap

```promql
sum(rate(http_request_duration_seconds_bucket[5m])) by (le)
```

## Troubleshooting

### Prometheus Not Scraping Targets

1. Check service discovery:
   ```bash
   kubectl get endpoints -n maas-services
   ```

2. Verify pod annotations:
   ```yaml
   prometheus.io/scrape: "true"
   prometheus.io/port: "8080"
   prometheus.io/path: "/metrics"
   ```

3. Check Prometheus logs:
   ```bash
   kubectl logs -n monitoring deployment/prometheus
   ```

### Grafana Dashboards Not Loading

1. Verify datasource connection in Grafana UI
2. Check Prometheus service is accessible:
   ```bash
   kubectl get svc -n monitoring prometheus
   ```

### Loki Not Receiving Logs

1. Check Promtail pods are running:
   ```bash
   kubectl get pods -n monitoring -l app=promtail
   ```

2. Check Promtail logs:
   ```bash
   kubectl logs -n monitoring daemonset/promtail
   ```

### Jaeger Not Showing Traces

1. Verify services are sending traces to correct endpoint
2. Check Jaeger collector logs:
   ```bash
   kubectl logs -n monitoring deployment/jaeger
   ```

## Best Practices

1. **Label Consistency** - Use consistent label names across all services
2. **Cardinality** - Avoid high-cardinality labels (e.g., user IDs, timestamps)
3. **Metrics Naming** - Follow Prometheus naming conventions (`<namespace>_<name>_<unit>`)
4. **Retention** - Configure appropriate retention periods (default: 30 days)
5. **Resource Limits** - Set appropriate resource requests and limits
6. **Backup** - Regularly backup Prometheus data and Grafana dashboards
7. **Security** - Enable authentication and TLS in production

## Performance Tuning

### Prometheus

```yaml
# Increase scrape interval for less critical services
scrape_interval: 30s

# Enable compression
scrape_configs:
  - job_name: 'heavy-traffic-service'
    metric_relabel_configs:
      - source_labels: [__name__]
        regex: 'expensive_metric_.*'
        action: drop
```

### Loki

```yaml
# Adjust chunk size for better compression
chunk_target_size: 1536000

# Configure retention
table_manager:
  retention_period: 720h  # 30 days
```

## Maintenance

### Prometheus Data Cleanup

```bash
# Delete old data
kubectl exec -n monitoring prometheus-0 -- \
  promtool tsdb delete --time-range=2023-01-01T00:00:00Z,2023-06-01T00:00:00Z /prometheus
```

### Grafana Dashboard Backup

```bash
# Export all dashboards
./scripts/backup-dashboards.sh
```

## Support

For issues or questions:
- Slack: #platform-monitoring
- Email: platform-team@maas.com
- Documentation: https://docs.maas.com/monitoring
