# Object Storage Module - S3/GCS/Azure Blob compatible

locals {
  bucket_full_name = var.bucket_name
}

###############################################################################
# OUTPUTS (Placeholder)
###############################################################################

output "bucket_name" {
  description = "Bucket name"
  value       = local.bucket_full_name
}

output "bucket_arn" {
  description = "Bucket ARN"
  value       = "arn:aws:s3:::${local.bucket_full_name}"
}

output "bucket_endpoint" {
  description = "Bucket endpoint"
  value       = "https://s3.${var.region}.amazonaws.com/${local.bucket_full_name}"
}

output "bucket_domain_name" {
  description = "Bucket domain name"
  value       = "${local.bucket_full_name}.s3.${var.region}.amazonaws.com"
}
