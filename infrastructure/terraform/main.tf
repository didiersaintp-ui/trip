###############################################################################
# MaaS Platform - Terraform Main Configuration
# This file orchestrates all infrastructure modules
###############################################################################

locals {
  common_tags = merge(
    var.tags,
    {
      Environment = var.environment
      Region      = var.region
      CloudProvider = var.cloud_provider
    }
  )
}

###############################################################################
# NETWORKING MODULE
###############################################################################

module "networking" {
  source = "./modules/networking"

  project_name         = var.project_name
  environment          = var.environment
  region               = var.region
  cloud_provider       = var.cloud_provider
  vpc_cidr             = var.vpc_cidr
  private_subnet_cidrs = var.private_subnet_cidrs
  public_subnet_cidrs  = var.public_subnet_cidrs
  enable_nat_gateway   = var.enable_nat_gateway
  tags                 = local.common_tags
}

###############################################################################
# KUBERNETES CLUSTER MODULE
###############################################################################

module "kubernetes_cluster" {
  source = "./modules/kubernetes-cluster"

  project_name       = var.project_name
  environment        = var.environment
  region             = var.region
  cloud_provider     = var.cloud_provider
  cluster_name       = "${var.project_name}-${var.environment}"
  kubernetes_version = var.kubernetes_version
  node_pools         = var.node_pools

  vpc_id             = module.networking.vpc_id
  private_subnet_ids = module.networking.private_subnet_ids
  public_subnet_ids  = module.networking.public_subnet_ids

  allowed_cidr_blocks = var.allowed_cidr_blocks
  tags                = local.common_tags

  depends_on = [module.networking]
}

###############################################################################
# MANAGED DATABASE MODULE (PostgreSQL)
###############################################################################

module "database" {
  count  = var.postgresql_enabled ? 1 : 0
  source = "./modules/database"

  project_name         = var.project_name
  environment          = var.environment
  region               = var.region
  cloud_provider       = var.cloud_provider

  engine_version       = var.postgresql_version
  instance_type        = var.postgresql_instance_type
  allocated_storage    = var.postgresql_storage_size
  multi_az             = var.postgresql_multi_az

  vpc_id               = module.networking.vpc_id
  subnet_ids           = module.networking.private_subnet_ids
  allowed_cidr_blocks  = var.allowed_cidr_blocks

  backup_retention_period = var.postgresql_backup_retention_days
  enable_encryption    = var.enable_encryption_at_rest

  tags = local.common_tags

  depends_on = [module.networking]
}

###############################################################################
# MANAGED REDIS MODULE
###############################################################################

module "redis" {
  count  = var.redis_enabled ? 1 : 0
  source = "./modules/redis"

  project_name       = var.project_name
  environment        = var.environment
  region             = var.region
  cloud_provider     = var.cloud_provider

  engine_version     = var.redis_version
  node_type          = var.redis_node_type
  num_cache_nodes    = var.redis_num_cache_nodes

  vpc_id             = module.networking.vpc_id
  subnet_ids         = module.networking.private_subnet_ids
  allowed_cidr_blocks = var.allowed_cidr_blocks

  enable_encryption  = var.enable_encryption_at_rest

  tags = local.common_tags

  depends_on = [module.networking]
}

###############################################################################
# OBJECT STORAGE MODULE
###############################################################################

module "storage" {
  source = "./modules/storage"

  project_name          = var.project_name
  environment           = var.environment
  region                = var.region
  cloud_provider        = var.cloud_provider

  bucket_name           = "${var.storage_bucket_name}-${var.environment}"
  enable_versioning     = var.enable_storage_versioning
  lifecycle_rules       = var.storage_lifecycle_rules
  enable_encryption     = var.enable_encryption_at_rest

  tags = local.common_tags
}

###############################################################################
# MONITORING MODULE
###############################################################################

module "monitoring" {
  count  = var.enable_monitoring ? 1 : 0
  source = "./modules/monitoring"

  project_name       = var.project_name
  environment        = var.environment
  region             = var.region
  cloud_provider     = var.cloud_provider

  cluster_name       = module.kubernetes_cluster.cluster_name
  cluster_endpoint   = module.kubernetes_cluster.cluster_endpoint

  enable_prometheus  = var.enable_monitoring
  enable_loki        = var.enable_logging
  enable_jaeger      = var.enable_tracing

  log_retention_days = var.log_retention_days

  tags = local.common_tags

  depends_on = [module.kubernetes_cluster]
}

###############################################################################
# RANDOM PASSWORDS FOR SECRETS
###############################################################################

resource "random_password" "postgresql_password" {
  count   = var.postgresql_enabled ? 1 : 0
  length  = 32
  special = true
}

resource "random_password" "redis_password" {
  count   = var.redis_enabled ? 1 : 0
  length  = 32
  special = false
}

resource "random_password" "rabbitmq_password" {
  length  = 32
  special = false
}

resource "random_password" "rabbitmq_erlang_cookie" {
  length  = 32
  special = false
}

resource "random_password" "jwt_secret" {
  length  = 64
  special = false
}

###############################################################################
# KUBERNETES SECRETS
###############################################################################

resource "kubernetes_secret" "postgres_secrets" {
  count = var.postgresql_enabled ? 1 : 0

  metadata {
    name      = "postgres-secrets"
    namespace = "default"
  }

  data = {
    password = var.postgresql_enabled ? module.database[0].postgresql_password : ""
    host     = var.postgresql_enabled ? module.database[0].postgresql_endpoint : ""
    port     = var.postgresql_enabled ? tostring(module.database[0].postgresql_port) : ""
    username = var.postgresql_enabled ? module.database[0].postgresql_username : ""
  }

  type = "Opaque"

  depends_on = [module.kubernetes_cluster, module.database]
}

resource "kubernetes_secret" "redis_secrets" {
  count = var.redis_enabled ? 1 : 0

  metadata {
    name      = "redis-secrets"
    namespace = "default"
  }

  data = {
    password = var.redis_enabled ? module.redis[0].redis_auth_token : ""
    host     = var.redis_enabled ? module.redis[0].redis_endpoint : ""
    port     = var.redis_enabled ? tostring(module.redis[0].redis_port) : ""
  }

  type = "Opaque"

  depends_on = [module.kubernetes_cluster, module.redis]
}

resource "kubernetes_secret" "rabbitmq_secrets" {
  metadata {
    name      = "rabbitmq-secrets"
    namespace = "default"
  }

  data = {
    password      = random_password.rabbitmq_password.result
    erlang-cookie = random_password.rabbitmq_erlang_cookie.result
  }

  type = "Opaque"

  depends_on = [module.kubernetes_cluster]
}

resource "kubernetes_secret" "jwt_secrets" {
  metadata {
    name      = "jwt-secrets"
    namespace = "default"
  }

  data = {
    secret = random_password.jwt_secret.result
  }

  type = "Opaque"

  depends_on = [module.kubernetes_cluster]
}
