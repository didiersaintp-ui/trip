# MaaS Platform Observability Stack

Complete observability solution for the MaaS (Mobility as a Service) platform, implementing the three pillars of observability: **Metrics**, **Logs**, and **Traces**.

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                      MaaS Microservices                          │
│  BookingService | UserService | PaymentService | ...            │
└────────┬──────────────┬──────────────┬──────────────────────────┘
         │              │              │
         │ Metrics      │ Logs         │ Traces
         ▼              ▼              ▼
    ┌─────────┐   ┌─────────┐   ┌─────────┐
    │Prometheus│   │  Loki   │   │ Jaeger  │
    └────┬────┘   └────┬────┘   └────┬────┘
         │              │              │
         └──────────────┴──────────────┘
                        │
                        ▼
                  ┌──────────┐
                  │ Grafana  │  ← Visualization
                  └──────────┘
```

## Components

### Metrics (Prometheus Stack)
- **Prometheus**: Time-series database for metrics
- **Alertmanager**: Alert routing and management
- **Node Exporter**: System-level metrics
- **cAdvisor**: Container metrics

### Logs (Loki Stack)
- **Loki**: Log aggregation system
- **Promtail**: Log collection agent (DaemonSet)

### Traces (Jaeger)
- **Jaeger**: Distributed tracing system
- **OpenTelemetry Collector**: Trace collection (optional)

### Visualization
- **Grafana**: Unified dashboards for metrics, logs, and traces

## Quick Start

### Prerequisites

- Kubernetes cluster (v1.20+)
- `kubectl` configured
- At least 16GB RAM and 4 CPU cores
- Persistent storage provisioner

### Installation

```bash
# Clone the repository
cd infrastructure/observability

# Make scripts executable
chmod +x scripts/*.sh

# Deploy the entire stack
./scripts/setup-monitoring.sh
```

This will deploy:
- ✅ Prometheus with alerts and recording rules
- ✅ Grafana with pre-configured dashboards
- ✅ Loki with Promtail for log collection
- ✅ Jaeger for distributed tracing
- ✅ Alertmanager for alert management
- ✅ Node Exporter and cAdvisor for infrastructure metrics

### Access Dashboards

#### Local Development (Port-Forward)

```bash
# Grafana
./scripts/port-forward-grafana.sh
# Access: http://localhost:3000
# Credentials: admin / changeme123!

# Prometheus
./scripts/port-forward-prometheus.sh
# Access: http://localhost:9090

# Jaeger
./scripts/port-forward-jaeger.sh
# Access: http://localhost:16686
```

#### Production (NodePort)

The services are exposed via NodePort:
- Grafana: `http://<node-ip>:30300`
- Prometheus: `http://<node-ip>:30090`
- Jaeger: `http://<node-ip>:30686`
- Alertmanager: `http://<node-ip>:30093`

## Directory Structure

```
observability/
├── prometheus/                    # Prometheus configuration
│   ├── prometheus.yml            # Main configuration
│   ├── alerts.yml                # Alert rules
│   ├── recording-rules.yml       # Recording rules
│   ├── prometheus-rbac.yaml      # RBAC permissions
│   ├── prometheus-configmap.yaml
│   ├── prometheus-deployment.yaml
│   └── prometheus-service.yaml
│
├── grafana/                       # Grafana configuration
│   ├── grafana.yml               # Grafana config
│   ├── datasources/              # Datasource definitions
│   │   └── datasources.yaml
│   ├── dashboards/               # Pre-built dashboards
│   │   ├── overview.json
│   │   ├── microservices.json
│   │   ├── databases.json
│   │   ├── redis.json
│   │   ├── rabbitmq.json
│   │   ├── api-performance.json
│   │   ├── business-metrics.json
│   │   └── slo-dashboard.json
│   ├── grafana-deployment.yaml
│   └── grafana-service.yaml
│
├── loki/                          # Loki configuration
│   ├── loki-config.yaml
│   ├── promtail-config.yaml
│   ├── loki-deployment.yaml
│   └── promtail-daemonset.yaml
│
├── jaeger/                        # Jaeger configuration
│   ├── jaeger-all-in-one.yaml
│   ├── jaeger-service.yaml
│   ├── jaeger-ingress.yaml
│   └── otel-collector-config.yaml
│
├── alertmanager/                  # Alertmanager configuration
│   ├── alertmanager.yml
│   └── alertmanager-deployment.yaml
│
├── servicemonitors/               # Prometheus Operator ServiceMonitors
│   ├── maas-services-servicemonitor.yaml
│   └── infrastructure-servicemonitor.yaml
│
├── node-exporter-daemonset.yaml  # Node metrics
├── cadvisor-daemonset.yaml       # Container metrics
│
├── docs/                          # Documentation
│   ├── MONITORING.md             # Monitoring guide
│   ├── ALERTING.md               # Alerting guide
│   ├── RUNBOOKS.md               # Incident runbooks
│   └── DASHBOARDS.md             # Dashboard guide
│
├── scripts/                       # Utility scripts
│   ├── setup-monitoring.sh       # Deploy stack
│   ├── cleanup-monitoring.sh     # Remove stack
│   ├── check-health.sh           # Health check
│   ├── port-forward-grafana.sh
│   ├── port-forward-prometheus.sh
│   ├── port-forward-jaeger.sh
│   ├── test-alerts.sh            # Test alerting
│   └── backup-dashboards.sh      # Backup Grafana dashboards
│
└── README.md                      # This file
```

## Grafana Dashboards

### 1. MaaS Platform Overview
High-level system health, request rates, error rates, and latency across all services.

### 2. Microservices Details
Deep dive into individual services using RED (Rate, Errors, Duration) and USE (Utilization, Saturation, Errors) methods.

### 3. Database Monitoring
PostgreSQL performance metrics: connections, cache hit ratio, query performance, deadlocks.

### 4. Redis Monitoring
Cache hit rate, memory usage, evictions, connected clients.

### 5. RabbitMQ Monitoring
Queue sizes, message rates, consumer health, memory usage.

### 6. API Performance
Endpoint-level latency, throughput, error rates, and response codes.

### 7. Business Metrics
Booking rates, payment success rates, notification delivery, revenue tracking.

### 8. SLO Dashboard
Service Level Objectives tracking, error budget monitoring, availability metrics.

## Alerting

### Alert Categories

- **Availability**: Service down, high error rate, pod crash looping
- **Performance**: High latency, slow queries, resource exhaustion
- **Database**: Connection issues, deadlocks, slow queries
- **Cache**: Redis down, high memory, evictions
- **Message Queue**: Queue backlog, no consumers, memory pressure
- **Business**: Booking failures, payment failures, low volume
- **Infrastructure**: Node not ready, pod not ready, disk full
- **SLO**: Error budget exhausted, burn rate high

### Alert Routing

- **Critical** → PagerDuty + Slack + Email
- **Warning** → Slack + Email
- **Info** → Email only

See [ALERTING.md](docs/ALERTING.md) for details.

## Service Instrumentation

### .NET Services with OpenTelemetry

```csharp
// Add packages
// OpenTelemetry
// OpenTelemetry.Exporter.Prometheus.AspNetCore
// OpenTelemetry.Instrumentation.AspNetCore
// OpenTelemetry.Exporter.Jaeger

// Configure in Program.cs
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .AddPrometheusExporter()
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

### Pod Annotations

Add these annotations to your service deployments:

```yaml
metadata:
  annotations:
    prometheus.io/scrape: "true"
    prometheus.io/port: "8080"
    prometheus.io/path: "/metrics"
```

## Monitoring Methodologies

### RED Method (Services)
- **Rate**: Requests per second
- **Errors**: Error rate
- **Duration**: Request latency

### USE Method (Resources)
- **Utilization**: % of resource in use
- **Saturation**: Queued work
- **Errors**: Error count

## Common Operations

### Check Stack Health

```bash
./scripts/check-health.sh
```

### View Logs

```bash
# Prometheus
kubectl logs -n monitoring deployment/prometheus

# Grafana
kubectl logs -n monitoring deployment/grafana

# Loki
kubectl logs -n monitoring statefulset/loki

# Promtail
kubectl logs -n monitoring daemonset/promtail
```

### Test Alerts

```bash
# Simulate service down
./scripts/test-alerts.sh service-down

# Simulate high CPU
./scripts/test-alerts.sh high-cpu

# Simulate high memory
./scripts/test-alerts.sh high-memory
```

### Backup Grafana Dashboards

```bash
./scripts/backup-dashboards.sh
```

### Cleanup

```bash
./scripts/cleanup-monitoring.sh
```

## Troubleshooting

### Prometheus not scraping targets

1. Check service discovery:
   ```bash
   kubectl get endpoints -n maas-services
   ```

2. Verify pod annotations are correct

3. Check Prometheus logs:
   ```bash
   kubectl logs -n monitoring deployment/prometheus
   ```

### Grafana dashboards show no data

1. Check datasource connection in Grafana UI
2. Verify Prometheus is accessible:
   ```bash
   kubectl get svc -n monitoring prometheus
   ```

### Loki not receiving logs

1. Check Promtail pods:
   ```bash
   kubectl get pods -n monitoring -l app=promtail
   ```

2. Check Promtail logs for errors:
   ```bash
   kubectl logs -n monitoring daemonset/promtail
   ```

## Performance Tuning

### Prometheus

- Default retention: 30 days
- Scrape interval: 15s
- Storage: 100Gi PVC

To increase retention:
```yaml
args:
  - '--storage.tsdb.retention.time=90d'
```

### Loki

- Default retention: 30 days (720h)
- Chunk size: 1.5MB

To adjust retention:
```yaml
table_manager:
  retention_period: 2160h  # 90 days
```

## Security Considerations

### Production Checklist

- [ ] Change default Grafana password
- [ ] Enable TLS for all services
- [ ] Configure proper RBAC
- [ ] Enable authentication for Prometheus
- [ ] Secure Alertmanager webhook URLs
- [ ] Use secrets for sensitive data
- [ ] Enable network policies
- [ ] Regular backup of Grafana dashboards
- [ ] Audit alert configurations
- [ ] Monitor monitoring stack itself

## Resources

- **Documentation**:
  - [Monitoring Guide](docs/MONITORING.md)
  - [Alerting Guide](docs/ALERTING.md)
  - [Runbooks](docs/RUNBOOKS.md)
  - [Dashboards Guide](docs/DASHBOARDS.md)

- **External Links**:
  - [Prometheus Documentation](https://prometheus.io/docs/)
  - [Grafana Documentation](https://grafana.com/docs/)
  - [Loki Documentation](https://grafana.com/docs/loki/)
  - [Jaeger Documentation](https://www.jaegertracing.io/docs/)

## Support

- **Slack**: #platform-monitoring
- **Email**: platform-team@maas.com
- **Issues**: Create an issue in the repository

## License

Internal use only - MaaS Platform
