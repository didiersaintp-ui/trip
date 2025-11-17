# Networking Module - Cloud-agnostic VPC/Network setup

locals {
  vpc_name = "${var.project_name}-${var.environment}-vpc"
  availability_zones = slice(data.aws_availability_zones.available.names, 0, 3)
}

# Mock data source - replace with actual provider
data "aws_availability_zones" "available" {
  state = "available"
}

###############################################################################
# OUTPUTS (Placeholder - implement based on cloud provider)
###############################################################################

output "vpc_id" {
  description = "VPC ID"
  value       = "vpc-placeholder-${var.environment}"
}

output "private_subnet_ids" {
  description = "Private subnet IDs"
  value       = ["subnet-private-1", "subnet-private-2", "subnet-private-3"]
}

output "public_subnet_ids" {
  description = "Public subnet IDs"
  value       = ["subnet-public-1", "subnet-public-2", "subnet-public-3"]
}

output "nat_gateway_ips" {
  description = "NAT Gateway IPs"
  value       = ["1.2.3.4", "5.6.7.8", "9.10.11.12"]
}

output "vpc_cidr" {
  description = "VPC CIDR block"
  value       = var.vpc_cidr
}
