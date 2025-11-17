# PostgreSQL Database Module - Managed Database Service

locals {
  db_identifier = "${var.project_name}-${var.environment}-postgres"
  master_username = "maas_admin"
}

# Generate random password
resource "random_password" "master_password" {
  length  = 32
  special = true
}

###############################################################################
# OUTPUTS (Placeholder)
###############################################################################

output "postgresql_endpoint" {
  description = "PostgreSQL endpoint"
  value       = "${local.db_identifier}.postgres.database.local"
  sensitive   = true
}

output "postgresql_port" {
  description = "PostgreSQL port"
  value       = 5432
}

output "postgresql_username" {
  description = "PostgreSQL username"
  value       = local.master_username
  sensitive   = true
}

output "postgresql_password" {
  description = "PostgreSQL password"
  value       = random_password.master_password.result
  sensitive   = true
}

output "postgresql_database" {
  description = "PostgreSQL database name"
  value       = "maas_master"
}
