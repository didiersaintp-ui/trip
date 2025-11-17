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

variable "cluster_name" {
  description = "Kubernetes cluster name"
  type        = string
}

variable "cluster_endpoint" {
  description = "Kubernetes cluster endpoint"
  type        = string
}

variable "enable_prometheus" {
  description = "Enable Prometheus"
  type        = bool
}

variable "enable_loki" {
  description = "Enable Loki"
  type        = bool
}

variable "enable_jaeger" {
  description = "Enable Jaeger"
  type        = bool
}

variable "log_retention_days" {
  description = "Log retention in days"
  type        = number
}

variable "tags" {
  description = "Resource tags"
  type        = map(string)
}
