# MaaS Platform Helm Chart

Complete Helm chart for deploying the entire MaaS (Mobility as a Service) platform on Kubernetes.

## Prerequisites

- Kubernetes 1.24+
- Helm 3.10+
- cert-manager (for TLS certificates)
- NGINX Ingress Controller
- Persistent Volume provisioner

## Components

### Infrastructure
- **PostgreSQL 16** with PostGIS 3.4 (Bitnami chart)
- **Redis 7** with Sentinel (Bitnami chart)
- **RabbitMQ 3.12** with management plugin (Bitnami chart)

### Monitoring & Observability
- **Prometheus** with Grafana (kube-prometheus-stack)
- **Loki** for log aggregation (loki-stack)
- **Jaeger** for distributed tracing

### Microservices (.NET 8)
- User Service (Authentication & Authorization)
- Fleet Service (Vehicle Management)
- Routing Service (Trip Planning)
- Booking Service (Reservations)
- Payment Service (Transactions)
- Notification Service (Email, SMS, Push)
- Analytics Service (Data Processing & BI)
- Integration Service (External APIs, GTFS, MDS)

### Routing Engines
- **OpenTripPlanner** (Multimodal routing)
- **OSRM** (Car routing)

## Installation

### 1. Add Required Helm Repositories

```bash
helm repo add bitnami https://charts.bitnami.com/bitnami
helm repo add prometheus-community https://prometheus-community.github.io/helm-charts
helm repo add grafana https://grafana.github.io/helm-charts
helm repo add jaegertracing https://jaegertracing.github.io/helm-charts
helm repo update
```

### 2. Create Secrets

```bash
# Database passwords
kubectl create secret generic postgres-secrets \
  --from-literal=password='your-secure-postgres-password'

# Redis password
kubectl create secret generic redis-secrets \
  --from-literal=password='your-secure-redis-password'

# RabbitMQ credentials
kubectl create secret generic rabbitmq-secrets \
  --from-literal=password='your-secure-rabbitmq-password' \
  --from-literal=erlang-cookie='your-secure-erlang-cookie'

# JWT Secret (min 32 characters)
kubectl create secret generic jwt-secrets \
  --from-literal=secret='your-256-bit-jwt-secret-key-minimum-32-characters-long'

# Stripe (for payment service)
kubectl create secret generic stripe-secrets \
  --from-literal=secret-key='sk_live_your_stripe_key' \
  --from-literal=publishable-key='pk_live_your_stripe_key' \
  --from-literal=webhook-secret='whsec_your_webhook_secret'
```

### 3. Development Deployment

```bash
helm install maas-platform . \
  -f values.yaml \
  -f values-dev.yaml \
  --set postgresql.auth.password='dev-postgres-password' \
  --set redis.auth.password='dev-redis-password' \
  --set rabbitmq.auth.password='dev-rabbitmq-password' \
  --set rabbitmq.auth.erlangCookie='dev-erlang-cookie' \
  --set services.userService.secrets.jwt.secret='dev-jwt-secret-minimum-32-chars' \
  --namespace maas-dev \
  --create-namespace
```

### 4. Production Deployment

```bash
helm install maas-platform . \
  -f values.yaml \
  -f values-prod.yaml \
  --set-string postgresql.auth.password="$(kubectl get secret postgres-secrets -o jsonpath='{.data.password}' | base64 -d)" \
  --set-string redis.auth.password="$(kubectl get secret redis-secrets -o jsonpath='{.data.password}' | base64 -d)" \
  --set-string rabbitmq.auth.password="$(kubectl get secret rabbitmq-secrets -o jsonpath='{.data.password}' | base64 -d)" \
  --set-string rabbitmq.auth.erlangCookie="$(kubectl get secret rabbitmq-secrets -o jsonpath='{.data.erlang-cookie}' | base64 -d)" \
  --set-string services.userService.secrets.jwt.secret="$(kubectl get secret jwt-secrets -o jsonpath='{.data.secret}' | base64 -d)" \
  --namespace maas-prod \
  --create-namespace
```

## Upgrade

```bash
helm upgrade maas-platform . \
  -f values.yaml \
  -f values-prod.yaml \
  --namespace maas-prod
```

## Uninstall

```bash
helm uninstall maas-platform --namespace maas-prod
```

## Configuration

See `values.yaml` for all configuration options.

### Key Configuration Sections

- `postgresql.*` - Database configuration
- `redis.*` - Cache configuration
- `rabbitmq.*` - Message broker configuration
- `monitoring.*` - Observability stack
- `services.*` - Microservices configuration
- `routingEngines.*` - Routing engines configuration

## Monitoring

### Access Grafana

```bash
kubectl port-forward svc/prometheus-grafana 3000:80 -n maas-prod
```

Open http://localhost:3000 (default credentials: admin / [set in values])

### Access Jaeger

```bash
kubectl port-forward svc/jaeger-query 16686:80 -n maas-prod
```

Open http://localhost:16686

### Access Prometheus

```bash
kubectl port-forward svc/prometheus-kube-prometheus-prometheus 9090:9090 -n maas-prod
```

Open http://localhost:9090

## Backup & Restore

Backups are configured via CronJobs and run daily at 2 AM by default.

### Manual Backup

```bash
kubectl create job --from=cronjob/postgres-backup manual-backup-$(date +%Y%m%d-%H%M%S) -n maas-prod
```

### Restore from Backup

```bash
# See backup documentation for restore procedures
```

## Troubleshooting

### Check Pod Status

```bash
kubectl get pods -n maas-prod
```

### View Logs

```bash
kubectl logs -f deployment/user-service -n maas-prod
```

### Debug Pod Issues

```bash
kubectl describe pod <pod-name> -n maas-prod
```

## Support

For issues and questions, please contact: team@maas-platform.com
