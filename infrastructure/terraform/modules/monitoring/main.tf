# Monitoring Module - Observability Stack Configuration

locals {
  monitoring_namespace = "monitoring"
}

###############################################################################
# OUTPUTS (Placeholder)
###############################################################################

output "grafana_endpoint" {
  description = "Grafana endpoint"
  value       = "https://grafana.${var.project_name}-${var.environment}.com"
}

output "prometheus_endpoint" {
  description = "Prometheus endpoint"
  value       = "https://prometheus.${var.project_name}-${var.environment}.com"
}

output "jaeger_endpoint" {
  description = "Jaeger endpoint"
  value       = var.enable_jaeger ? "https://jaeger.${var.project_name}-${var.environment}.com" : null
}

output "loki_endpoint" {
  description = "Loki endpoint"
  value       = var.enable_loki ? "https://loki.${var.project_name}-${var.environment}.com" : null
}
