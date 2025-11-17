variable "project_name" {
  description = "Project name"
  type        = string
}

variable "environment" {
  description = "Environment name"
  type        = string
}

variable "region" {
  description = "Cloud region"
  type        = string
}

variable "cloud_provider" {
  description = "Cloud provider"
  type        = string
}

variable "bucket_name" {
  description = "Bucket name"
  type        = string
}

variable "enable_versioning" {
  description = "Enable versioning"
  type        = bool
}

variable "lifecycle_rules" {
  description = "Lifecycle rules"
  type = list(object({
    enabled                       = bool
    transition_days               = number
    transition_storage_class      = string
    expiration_days              = number
  }))
}

variable "enable_encryption" {
  description = "Enable encryption"
  type        = bool
}

variable "tags" {
  description = "Resource tags"
  type        = map(string)
}
