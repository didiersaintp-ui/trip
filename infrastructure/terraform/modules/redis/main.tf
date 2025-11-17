# Redis Module - Managed Cache Service

locals {
  redis_cluster_id = "${var.project_name}-${var.environment}-redis"
}

# Generate random auth token
resource "random_password" "auth_token" {
  length  = 32
  special = false
}

###############################################################################
# OUTPUTS (Placeholder)
###############################################################################

output "redis_endpoint" {
  description = "Redis endpoint"
  value       = "${local.redis_cluster_id}.redis.cache.local"
  sensitive   = true
}

output "redis_port" {
  description = "Redis port"
  value       = 6379
}

output "redis_auth_token" {
  description = "Redis auth token"
  value       = random_password.auth_token.result
  sensitive   = true
}

output "redis_connection_string" {
  description = "Redis connection string"
  value       = "${local.redis_cluster_id}.redis.cache.local:6379"
  sensitive   = true
}
