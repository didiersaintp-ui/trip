###############################################################################
# GENERAL CONFIGURATION
###############################################################################

variable "project_name" {
  description = "Name of the MaaS project"
  type        = string
  default     = "maas-platform"
}

variable "environment" {
  description = "Environment name (dev, staging, prod)"
  type        = string
  validation {
    condition     = contains(["dev", "staging", "prod"], var.environment)
    error_message = "Environment must be dev, staging, or prod."
  }
}

variable "region" {
  description = "Cloud provider region"
  type        = string
  default     = "eu-west-1"
}

variable "cloud_provider" {
  description = "Cloud provider to use (scaleway, aws, gcp, azure, ovh)"
  type        = string
  default     = "scaleway"
  validation {
    condition     = contains(["scaleway", "aws", "gcp", "azure", "ovh"], var.cloud_provider)
    error_message = "Cloud provider must be one of: scaleway, aws, gcp, azure, ovh."
  }
}

###############################################################################
# KUBERNETES CLUSTER
###############################################################################

variable "kubernetes_version" {
  description = "Kubernetes version"
  type        = string
  default     = "1.28"
}

variable "cluster_name" {
  description = "Kubernetes cluster name"
  type        = string
  default     = "maas-cluster"
}

variable "node_pools" {
  description = "Node pool configurations"
  type = map(object({
    instance_type = string
    min_nodes     = number
    max_nodes     = number
    node_labels   = map(string)
    node_taints   = list(object({
      key    = string
      value  = string
      effect = string
    }))
  }))
  default = {
    backend = {
      instance_type = "t3.xlarge"  # 4 vCPU, 16GB RAM
      min_nodes     = 3
      max_nodes     = 10
      node_labels = {
        "workload-type" = "backend"
      }
      node_taints = []
    }
    database = {
      instance_type = "t3.2xlarge"  # 8 vCPU, 32GB RAM
      min_nodes     = 2
      max_nodes     = 5
      node_labels = {
        "workload-type" = "database"
      }
      node_taints = [
        {
          key    = "database"
          value  = "true"
          effect = "NoSchedule"
        }
      ]
    }
    routing = {
      instance_type = "c5.2xlarge"  # 8 vCPU, 16GB RAM (CPU optimized)
      min_nodes     = 2
      max_nodes     = 10
      node_labels = {
        "workload-type" = "routing"
      }
      node_taints = []
    }
    monitoring = {
      instance_type = "t3.large"  # 2 vCPU, 8GB RAM
      min_nodes     = 2
      max_nodes     = 4
      node_labels = {
        "workload-type" = "monitoring"
      }
      node_taints = []
    }
  }
}

###############################################################################
# NETWORKING
###############################################################################

variable "vpc_cidr" {
  description = "CIDR block for VPC"
  type        = string
  default     = "10.0.0.0/16"
}

variable "private_subnet_cidrs" {
  description = "CIDR blocks for private subnets"
  type        = list(string)
  default     = ["10.0.1.0/24", "10.0.2.0/24", "10.0.3.0/24"]
}

variable "public_subnet_cidrs" {
  description = "CIDR blocks for public subnets"
  type        = list(string)
  default     = ["10.0.101.0/24", "10.0.102.0/24", "10.0.103.0/24"]
}

variable "enable_nat_gateway" {
  description = "Enable NAT Gateway for private subnets"
  type        = bool
  default     = true
}

###############################################################################
# MANAGED DATABASES
###############################################################################

variable "postgresql_enabled" {
  description = "Enable managed PostgreSQL"
  type        = bool
  default     = true
}

variable "postgresql_version" {
  description = "PostgreSQL version"
  type        = string
  default     = "16"
}

variable "postgresql_instance_type" {
  description = "PostgreSQL instance type"
  type        = string
  default     = "db.r6g.xlarge"  # 4 vCPU, 32GB RAM
}

variable "postgresql_storage_size" {
  description = "PostgreSQL storage size in GB"
  type        = number
  default     = 100
}

variable "postgresql_backup_retention_days" {
  description = "Number of days to retain backups"
  type        = number
  default     = 30
}

variable "postgresql_multi_az" {
  description = "Enable Multi-AZ deployment"
  type        = bool
  default     = true
}

variable "redis_enabled" {
  description = "Enable managed Redis"
  type        = bool
  default     = true
}

variable "redis_version" {
  description = "Redis version"
  type        = string
  default     = "7.0"
}

variable "redis_node_type" {
  description = "Redis node type"
  type        = string
  default     = "cache.r6g.large"  # 2 vCPU, 13.07GB RAM
}

variable "redis_num_cache_nodes" {
  description = "Number of cache nodes"
  type        = number
  default     = 3
}

###############################################################################
# STORAGE
###############################################################################

variable "storage_bucket_name" {
  description = "Name of the object storage bucket for GTFS files"
  type        = string
  default     = "maas-gtfs-data"
}

variable "enable_storage_versioning" {
  description = "Enable versioning for object storage"
  type        = bool
  default     = true
}

variable "storage_lifecycle_rules" {
  description = "Lifecycle rules for object storage"
  type = list(object({
    enabled                       = bool
    transition_days               = number
    transition_storage_class      = string
    expiration_days              = number
  }))
  default = [
    {
      enabled                  = true
      transition_days          = 90
      transition_storage_class = "GLACIER"
      expiration_days         = 365
    }
  ]
}

###############################################################################
# MONITORING
###############################################################################

variable "enable_monitoring" {
  description = "Enable monitoring stack"
  type        = bool
  default     = true
}

variable "enable_logging" {
  description = "Enable centralized logging"
  type        = bool
  default     = true
}

variable "enable_tracing" {
  description = "Enable distributed tracing"
  type        = bool
  default     = true
}

variable "log_retention_days" {
  description = "Number of days to retain logs"
  type        = number
  default     = 30
}

###############################################################################
# SECURITY
###############################################################################

variable "allowed_cidr_blocks" {
  description = "CIDR blocks allowed to access the cluster"
  type        = list(string)
  default     = ["0.0.0.0/0"]  # WARNING: Restrict this in production
}

variable "enable_encryption_at_rest" {
  description = "Enable encryption at rest for all resources"
  type        = bool
  default     = true
}

variable "enable_encryption_in_transit" {
  description = "Enable encryption in transit"
  type        = bool
  default     = true
}

###############################################################################
# BACKUP & DISASTER RECOVERY
###############################################################################

variable "enable_automated_backups" {
  description = "Enable automated backups"
  type        = bool
  default     = true
}

variable "backup_retention_period" {
  description = "Backup retention period in days"
  type        = number
  default     = 30
}

variable "backup_schedule" {
  description = "Cron schedule for backups"
  type        = string
  default     = "0 2 * * *"  # Daily at 2 AM
}

###############################################################################
# TAGS
###############################################################################

variable "tags" {
  description = "Tags to apply to all resources"
  type        = map(string)
  default = {
    Project     = "MaaS Platform"
    ManagedBy   = "Terraform"
  }
}
