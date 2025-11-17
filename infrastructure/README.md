# MaaS Platform - Infrastructure

Complete infrastructure setup for the MaaS (Mobility as a Service) platform including Docker Compose, Kubernetes Helm charts, Terraform modules, and deployment scripts.

## Directory Structure

```
infrastructure/
├── docker/                  # Docker Compose for local development
│   ├── docker-compose.yml  # Complete stack definition
│   ├── config/             # Configuration files
│   └── scripts/            # Database initialization scripts
├── kubernetes/
│   └── helm/               # Kubernetes Helm charts
│       ├── charts/         # Microservice charts
│       ├── infrastructure/ # Infrastructure charts
│       └── maas-platform/  # Parent umbrella chart
├── terraform/              # Infrastructure as Code
│   ├── modules/            # Reusable Terraform modules
│   ├── environments/       # Environment configs (dev/staging/prod)
│   ├── main.tf
│   ├── variables.tf
│   ├── outputs.tf
│   └── versions.tf
└── scripts/                # Utility scripts
    ├── setup-local.sh      # Local environment setup
    ├── deploy-dev.sh       # Deploy to development
    ├── deploy-staging.sh   # Deploy to staging
    ├── deploy-prod.sh      # Deploy to production
    ├── migrate-databases.sh # Run EF Core migrations
    ├── backup.sh           # Backup databases
    ├── restore.sh          # Restore from backup
    ├── scale.sh            # Scale services
    └── logs.sh             # View aggregated logs
```

## Quick Start

### Local Development

```bash
# Setup complete local environment with Docker Compose
cd infrastructure
./scripts/setup-local.sh

# All services will be available at:
# - Services: http://localhost:5001-5008
# - pgAdmin: http://localhost:5050
# - Grafana: http://localhost:3000
# - Jaeger: http://localhost:16686
```

### Kubernetes Deployment

#### Development Environment

```bash
# Deploy to dev cluster
./scripts/deploy-dev.sh

# Access services
kubectl port-forward -n maas-dev svc/user-service 5001:80
```

#### Staging Environment

```bash
# Deploy to staging cluster
./scripts/deploy-staging.sh
```

#### Production Environment

```bash
# Deploy to production (requires confirmation)
./scripts/deploy-prod.sh
```

## Infrastructure Components

### Docker Compose

**Location**: `docker/`

Complete local development stack with:
- PostgreSQL 16 + PostGIS 3.4
- Redis 7 with persistence
- RabbitMQ 3.12 with management
- All 8 microservices (.NET 8)
- OpenTripPlanner (multimodal routing)
- OSRM (car routing)
- Nominatim (geocoding)
- Prometheus + Grafana (monitoring)
- Jaeger (distributed tracing)
- Loki + Promtail (logging)
- pgAdmin (database management)
- Redis Commander (cache management)

**Usage**:
```bash
cd docker
docker-compose up -d
docker-compose logs -f
docker-compose down
```

### Helm Charts

**Location**: `kubernetes/helm/`

Production-ready Kubernetes charts with:
- Horizontal Pod Autoscaling (HPA)
- Pod Disruption Budgets (PDB)
- Resource limits and requests
- Health checks (liveness/readiness)
- Service Monitors (Prometheus)
- Ingress routes with TLS
- ConfigMaps and Secrets
- Network policies

**Microservices**:
- user-service (Authentication & Authorization)
- fleet-service (Vehicle Management)
- routing-service (Trip Planning)
- booking-service (Reservations)
- payment-service (Transactions)
- notification-service (Messaging)
- analytics-service (Data Processing)
- integration-service (External APIs)

**Infrastructure**:
- PostgreSQL (Bitnami chart)
- Redis (Bitnami chart)
- RabbitMQ (Bitnami chart)
- Prometheus + Grafana (kube-prometheus-stack)
- Loki (loki-stack)
- Jaeger (jaeger chart)

**Parent Chart**:
```bash
cd kubernetes/helm/maas-platform

# Development
helm install maas-platform . -f values-dev.yaml

# Staging
helm install maas-platform . -f values-staging.yaml

# Production
helm install maas-platform . -f values-prod.yaml
```

### Terraform

**Location**: `terraform/`

Multi-cloud Infrastructure as Code supporting:
- **Scaleway** (Kapsule)
- **AWS** (EKS)
- **Google Cloud** (GKE)
- **Azure** (AKS)
- **OVH** (Managed Kubernetes)

**Modules**:
- `kubernetes-cluster/` - Managed K8s cluster
- `database/` - PostgreSQL managed database
- `redis/` - Redis managed cache
- `networking/` - VPC, subnets, NAT gateway
- `monitoring/` - Observability stack
- `storage/` - Object storage for GTFS

**Deployment**:
```bash
cd terraform/environments/prod
terraform init
terraform plan
terraform apply
```

## Utility Scripts

All scripts are located in `scripts/` directory.

### setup-local.sh

Sets up complete local development environment.

```bash
./scripts/setup-local.sh
```

### deploy-*.sh

Deploys to specific environments.

```bash
./scripts/deploy-dev.sh
./scripts/deploy-staging.sh
./scripts/deploy-prod.sh  # Requires confirmation
```

### migrate-databases.sh

Runs EF Core migrations for all services.

```bash
./scripts/migrate-databases.sh <environment>
```

### backup.sh

Creates backup of PostgreSQL databases and K8s resources.

```bash
./scripts/backup.sh <environment>
```

### restore.sh

Restores databases from backup.

```bash
./scripts/restore.sh <environment> <backup-timestamp>
```

### scale.sh

Scales Kubernetes deployments.

```bash
# Scale specific service
./scripts/scale.sh dev user-service 5

# Scale all services
./scripts/scale.sh dev all 3
```

### logs.sh

Retrieves logs from Kubernetes pods.

```bash
# View logs from specific service
./scripts/logs.sh dev user-service 100

# View all logs
./scripts/logs.sh dev all 100

# Follow logs
./scripts/logs.sh dev user-service 100 true
```

## Environment Configuration

### Development
- **Purpose**: Local testing, feature development
- **Resources**: Minimal (single nodes, small instances)
- **HA**: Disabled
- **Backups**: 7 days retention
- **Monitoring**: Basic (Prometheus + Jaeger only)

### Staging
- **Purpose**: Pre-production testing, QA
- **Resources**: Medium (2-3 nodes per pool)
- **HA**: Partial (some services)
- **Backups**: 14 days retention
- **Monitoring**: Full stack

### Production
- **Purpose**: Live customer traffic
- **Resources**: High (5-20 nodes per pool with autoscaling)
- **HA**: Full (multi-AZ, replicated)
- **Backups**: 30 days retention
- **Monitoring**: Full stack with alerting

## Monitoring & Observability

### Metrics (Prometheus + Grafana)

Access Grafana:
```bash
kubectl port-forward -n maas-prod svc/grafana 3000:80
```

Open http://localhost:3000

### Logs (Loki)

View logs in Grafana using Loki data source.

### Traces (Jaeger)

Access Jaeger UI:
```bash
kubectl port-forward -n maas-prod svc/jaeger-query 16686:80
```

Open http://localhost:16686

## Security

### Secrets Management

Secrets are managed via:
- Environment variables (local development)
- Kubernetes Secrets (staging/production)
- External secret managers (recommended for production)

**Never commit secrets to Git!**

### Network Security

- Private subnets for databases and internal services
- Public subnets only for load balancers
- Network policies for pod-to-pod communication
- Security groups/firewall rules

### Encryption

- **At Rest**: All databases and storage encrypted
- **In Transit**: TLS for all external and internal communication
- **Secrets**: Encrypted in etcd (Kubernetes)

## Backup & Disaster Recovery

### Automated Backups

- **Frequency**: Daily at 2 AM
- **Retention**: 30 days (prod), 14 days (staging), 7 days (dev)
- **Location**: Cloud object storage
- **Type**: Full database dumps + Kubernetes resource definitions

### Manual Backup

```bash
./scripts/backup.sh prod
```

### Restore Procedure

```bash
# List available backups
ls /backups/maas-prod/

# Restore specific backup
./scripts/restore.sh prod 20241116-020000
```

## Troubleshooting

### Common Issues

#### Pods not starting
```bash
kubectl describe pod <pod-name> -n maas-dev
kubectl logs <pod-name> -n maas-dev
```

#### Database connection issues
```bash
# Check database pod
kubectl get pods -n maas-dev -l app.kubernetes.io/name=postgresql

# Check connection from service
kubectl exec -it <service-pod> -n maas-dev -- env | grep DATABASE
```

#### Service unavailable
```bash
# Check service and endpoints
kubectl get svc -n maas-dev
kubectl get endpoints -n maas-dev
```

### Logs

View aggregated logs:
```bash
./scripts/logs.sh prod all 500
```

### Health Checks

```bash
# Check all pods
kubectl get pods -n maas-prod

# Check deployments
kubectl get deployments -n maas-prod

# Check ingress
kubectl get ingress -n maas-prod
```

## Performance Tuning

### Resource Limits

Adjust in Helm values:
```yaml
resources:
  requests:
    cpu: 500m
    memory: 512Mi
  limits:
    cpu: 2000m
    memory: 1Gi
```

### Autoscaling

Configure HPA:
```yaml
autoscaling:
  enabled: true
  minReplicas: 3
  maxReplicas: 10
  targetCPUUtilizationPercentage: 70
```

### Database Tuning

See `infrastructure/kubernetes/helm/infrastructure/postgresql/values.yaml` for PostgreSQL configuration.

## Maintenance

### Updates

#### Kubernetes Version
```bash
# Update in Terraform
cd terraform/environments/prod
terraform apply
```

#### Helm Charts
```bash
helm repo update
helm upgrade maas-platform kubernetes/helm/maas-platform
```

#### Microservices
```bash
# Build new image
docker build -t maas-platform/user-service:v1.1.0 .

# Update deployment
kubectl set image deployment/user-service user-service=maas-platform/user-service:v1.1.0 -n maas-prod
```

### Cleanup

Remove old resources:
```bash
# Docker
docker system prune -a

# Kubernetes
kubectl delete pod --field-selector status.phase=Failed -n maas-prod
```

## Cost Optimization

### Development
- Use spot/preemptible instances
- Scale down when not in use
- Use local databases instead of managed services

### Production
- Reserved instances for baseline capacity
- Autoscaling for peak traffic
- Lifecycle policies for old data
- Regular resource audits

## Support

For issues and questions:
- **Documentation**: See individual README files
- **Team**: platform-team@maas-platform.com
- **Slack**: #maas-infrastructure

## License

Copyright (c) 2024 MaaS Platform Team. All rights reserved.
