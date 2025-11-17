# MaaS Platform - Terraform Infrastructure

Complete Infrastructure as Code for deploying the MaaS platform on multiple cloud providers.

## Supported Cloud Providers

- **Scaleway** (Kapsule)
- **AWS** (EKS)
- **Google Cloud** (GKE)
- **Azure** (AKS)
- **OVH** (Managed Kubernetes)

## Directory Structure

```
terraform/
├── main.tf              # Main orchestration
├── variables.tf         # Global variables
├── outputs.tf           # Global outputs
├── versions.tf          # Provider versions
├── modules/             # Reusable modules
│   ├── kubernetes-cluster/
│   ├── database/
│   ├── redis/
│   ├── networking/
│   ├── monitoring/
│   └── storage/
└── environments/        # Environment-specific configs
    ├── dev/
    ├── staging/
    └── prod/
```

## Prerequisites

1. **Terraform** >= 1.5.0
2. **Cloud Provider CLI** (aws-cli, gcloud, az, scw, etc.)
3. **kubectl** >= 1.24.0
4. **Helm** >= 3.10.0

## Quick Start

### 1. Configure Cloud Provider

#### Scaleway
```bash
export SCW_ACCESS_KEY="your-access-key"
export SCW_SECRET_KEY="your-secret-key"
export SCW_DEFAULT_PROJECT_ID="your-project-id"
export SCW_DEFAULT_REGION="fr-par"
```

#### AWS
```bash
export AWS_ACCESS_KEY_ID="your-access-key"
export AWS_SECRET_ACCESS_KEY="your-secret-key"
export AWS_REGION="eu-west-1"
```

#### Google Cloud
```bash
gcloud auth application-default login
export GOOGLE_PROJECT="your-project-id"
export GOOGLE_REGION="europe-west1"
```

### 2. Initialize Terraform

```bash
cd environments/dev
terraform init
```

### 3. Plan Deployment

```bash
terraform plan
```

### 4. Deploy Infrastructure

```bash
terraform apply
```

### 5. Get Kubernetes Config

```bash
terraform output -raw kubeconfig > ~/.kube/config-maas-dev
export KUBECONFIG=~/.kube/config-maas-dev
kubectl get nodes
```

## Environment Management

### Development

```bash
cd environments/dev
terraform init
terraform plan
terraform apply
```

Configuration:
- Minimal resources
- Single availability zone
- Local state backend
- Reduced costs

### Staging

```bash
cd environments/staging
terraform init
terraform plan
terraform apply
```

Configuration:
- Medium resources
- Multi availability zone
- Remote state backend (recommended)
- Production-like setup

### Production

```bash
cd environments/prod
terraform init
terraform plan
terraform apply
```

Configuration:
- High availability
- Multi availability zone
- Remote state backend (required)
- Full monitoring and backup
- Strict security policies

## Module Configuration

### Kubernetes Cluster

Deploys a managed Kubernetes cluster with:
- Multiple node pools (backend, database, routing, monitoring)
- Autoscaling
- Network policies
- Security groups

### Database

Managed PostgreSQL with:
- PostGIS extension support
- Automated backups
- Multi-AZ (production)
- Encryption at rest

### Redis

Managed Redis with:
- High availability
- Sentinel (if applicable)
- Encryption in transit
- Automatic failover

### Networking

VPC/Network with:
- Public and private subnets
- NAT Gateway
- Security groups
- Network ACLs

### Storage

Object storage with:
- Versioning
- Lifecycle policies
- Encryption
- Access logging

### Monitoring

Observability stack setup for:
- Prometheus (metrics)
- Loki (logs)
- Jaeger (tracing)
- Grafana (visualization)

## State Management

### Local State (Development)

```hcl
terraform {
  backend "local" {
    path = "terraform-dev.tfstate"
  }
}
```

### Remote State (Production)

#### S3 Backend (AWS)
```hcl
terraform {
  backend "s3" {
    bucket         = "maas-terraform-state-prod"
    key            = "prod/terraform.tfstate"
    region         = "eu-west-1"
    encrypt        = true
    dynamodb_table = "maas-terraform-locks-prod"
  }
}
```

#### GCS Backend (Google Cloud)
```hcl
terraform {
  backend "gcs" {
    bucket = "maas-terraform-state-prod"
    prefix = "terraform/state"
  }
}
```

## Security Best Practices

1. **Never commit secrets** - Use environment variables or secret managers
2. **Enable encryption** - All data at rest and in transit
3. **Restrict CIDR blocks** - Limit access to known IPs
4. **Use remote state** - S3/GCS with encryption and versioning
5. **Enable audit logging** - CloudTrail/Cloud Audit Logs
6. **Regular backups** - Automated with retention policies
7. **Network segmentation** - Public/private subnets
8. **Principle of least privilege** - IAM roles and policies

## Cost Optimization

### Development
- Use smaller instance types (DEV2-M, t3.small)
- Single availability zone
- Disable managed services (use Kubernetes-hosted)
- Minimal retention periods

### Staging
- Medium instance types (GP1-M, t3.medium)
- Single or dual availability zones
- Shorter retention periods (14 days)

### Production
- Right-sized instances (PRO2-M, t3.xlarge)
- Multi availability zones
- Full backups and retention (30 days)
- Reserved instances for long-term workloads

## Disaster Recovery

### Backup Strategy
- **Automated daily backups** at 2 AM
- **Retention**: 30 days (prod), 14 days (staging), 7 days (dev)
- **Cross-region replication** (production only)

### Recovery Procedures
1. Database restore from snapshot
2. Recreate Kubernetes cluster
3. Restore Helm deployments
4. Restore persistent volumes
5. Verify application health

## Monitoring & Alerting

Access monitoring dashboards:

```bash
# Grafana
kubectl port-forward -n monitoring svc/grafana 3000:80

# Prometheus
kubectl port-forward -n monitoring svc/prometheus 9090:9090

# Jaeger
kubectl port-forward -n monitoring svc/jaeger-query 16686:80
```

## Troubleshooting

### Terraform State Lock

```bash
# Remove stale lock (AWS)
terraform force-unlock <LOCK_ID>

# Or delete DynamoDB item manually
aws dynamodb delete-item --table-name maas-terraform-locks-prod \
  --key '{"LockID": {"S": "maas-terraform-state-prod/prod/terraform.tfstate"}}'
```

### Cluster Access Issues

```bash
# Refresh kubeconfig
terraform output -raw kubeconfig > ~/.kube/config

# Verify cluster
kubectl cluster-info
kubectl get nodes
```

### Resource Creation Failures

```bash
# View detailed logs
terraform apply -auto-approve -no-color 2>&1 | tee terraform.log

# Destroy and recreate
terraform destroy -target=module.kubernetes_cluster
terraform apply -target=module.kubernetes_cluster
```

## Upgrade Procedures

### Kubernetes Version

1. Update `kubernetes_version` in terraform.tfvars
2. Plan upgrade: `terraform plan`
3. Apply upgrade: `terraform apply`
4. Verify nodes: `kubectl get nodes`

### Terraform Version

1. Update required_version in versions.tf
2. Run `terraform init -upgrade`
3. Test with `terraform plan`
4. Apply changes if needed

## Support

For issues and questions:
- Documentation: [Internal Wiki]
- Team: platform-team@maas-platform.com
- Slack: #maas-infrastructure

## License

Copyright (c) 2024 MaaS Platform Team
