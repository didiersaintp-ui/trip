###############################################################################
# KUBERNETES CLUSTER OUTPUTS
###############################################################################

output "cluster_id" {
  description = "Kubernetes cluster ID"
  value       = module.kubernetes_cluster.cluster_id
}

output "cluster_endpoint" {
  description = "Kubernetes cluster endpoint"
  value       = module.kubernetes_cluster.cluster_endpoint
  sensitive   = true
}

output "cluster_ca_certificate" {
  description = "Kubernetes cluster CA certificate"
  value       = module.kubernetes_cluster.cluster_ca_certificate
  sensitive   = true
}

output "kubeconfig" {
  description = "kubectl configuration"
  value       = module.kubernetes_cluster.kubeconfig
  sensitive   = true
}

output "cluster_name" {
  description = "Kubernetes cluster name"
  value       = module.kubernetes_cluster.cluster_name
}

###############################################################################
# NETWORKING OUTPUTS
###############################################################################

output "vpc_id" {
  description = "VPC ID"
  value       = module.networking.vpc_id
}

output "private_subnet_ids" {
  description = "Private subnet IDs"
  value       = module.networking.private_subnet_ids
}

output "public_subnet_ids" {
  description = "Public subnet IDs"
  value       = module.networking.public_subnet_ids
}

output "nat_gateway_ips" {
  description = "NAT Gateway public IPs"
  value       = module.networking.nat_gateway_ips
}

###############################################################################
# DATABASE OUTPUTS
###############################################################################

output "postgresql_endpoint" {
  description = "PostgreSQL endpoint"
  value       = var.postgresql_enabled ? module.database[0].postgresql_endpoint : null
  sensitive   = true
}

output "postgresql_port" {
  description = "PostgreSQL port"
  value       = var.postgresql_enabled ? module.database[0].postgresql_port : null
}

output "postgresql_master_username" {
  description = "PostgreSQL master username"
  value       = var.postgresql_enabled ? module.database[0].postgresql_username : null
  sensitive   = true
}

output "postgresql_master_password" {
  description = "PostgreSQL master password"
  value       = var.postgresql_enabled ? module.database[0].postgresql_password : null
  sensitive   = true
}

output "redis_endpoint" {
  description = "Redis endpoint"
  value       = var.redis_enabled ? module.redis[0].redis_endpoint : null
  sensitive   = true
}

output "redis_port" {
  description = "Redis port"
  value       = var.redis_enabled ? module.redis[0].redis_port : null
}

output "redis_auth_token" {
  description = "Redis auth token"
  value       = var.redis_enabled ? module.redis[0].redis_auth_token : null
  sensitive   = true
}

###############################################################################
# STORAGE OUTPUTS
###############################################################################

output "storage_bucket_name" {
  description = "Object storage bucket name"
  value       = module.storage.bucket_name
}

output "storage_bucket_arn" {
  description = "Object storage bucket ARN"
  value       = module.storage.bucket_arn
}

output "storage_bucket_endpoint" {
  description = "Object storage bucket endpoint"
  value       = module.storage.bucket_endpoint
}

###############################################################################
# MONITORING OUTPUTS
###############################################################################

output "monitoring_stack_installed" {
  description = "Whether monitoring stack is installed"
  value       = var.enable_monitoring
}

output "grafana_endpoint" {
  description = "Grafana endpoint URL"
  value       = var.enable_monitoring ? module.monitoring[0].grafana_endpoint : null
}

output "prometheus_endpoint" {
  description = "Prometheus endpoint URL"
  value       = var.enable_monitoring ? module.monitoring[0].prometheus_endpoint : null
}

###############################################################################
# DEPLOYMENT INFORMATION
###############################################################################

output "deployment_instructions" {
  description = "Instructions for deploying the MaaS platform"
  value = <<-EOT

    ========================================
    MaaS Platform Deployment Instructions
    ========================================

    1. Configure kubectl:
       ${module.kubernetes_cluster.kubectl_config_command}

    2. Verify cluster access:
       kubectl get nodes

    3. Install NGINX Ingress Controller:
       kubectl apply -f https://raw.githubusercontent.com/kubernetes/ingress-nginx/main/deploy/static/provider/cloud/deploy.yaml

    4. Install cert-manager:
       kubectl apply -f https://github.com/cert-manager/cert-manager/releases/download/v1.13.3/cert-manager.yaml

    5. Create namespace:
       kubectl create namespace maas-${var.environment}

    6. Deploy MaaS platform using Helm:
       cd infrastructure/kubernetes/helm/maas-platform
       helm install maas-platform . \
         -f values.yaml \
         -f values-${var.environment}.yaml \
         --set-string postgresql.auth.password='${var.postgresql_enabled ? module.database[0].postgresql_password : ""}' \
         --namespace maas-${var.environment}

    7. Monitor deployment:
       kubectl get pods -n maas-${var.environment} -w

    Database Endpoint: ${var.postgresql_enabled ? module.database[0].postgresql_endpoint : "N/A"}
    Redis Endpoint: ${var.redis_enabled ? module.redis[0].redis_endpoint : "N/A"}
    Storage Bucket: ${module.storage.bucket_name}

    ========================================
  EOT
}

###############################################################################
# BACKUP CONFIGURATION
###############################################################################

output "backup_vault_name" {
  description = "Backup vault name"
  value       = var.enable_automated_backups ? "maas-${var.environment}-backup-vault" : null
}

output "backup_plan_id" {
  description = "Backup plan ID"
  value       = var.enable_automated_backups ? "maas-${var.environment}-backup-plan" : null
}
