# Production Environment - Terraform Configuration

terraform {
  # IMPORTANT: Configure remote state backend for production
  # backend "s3" {
  #   bucket         = "maas-terraform-state-prod"
  #   key            = "prod/terraform.tfstate"
  #   region         = "eu-west-1"
  #   encrypt        = true
  #   dynamodb_table = "maas-terraform-locks-prod"
  # }

  backend "local" {
    path = "terraform-prod.tfstate"
  }
}

# Use parent module
module "maas_platform" {
  source = "../../"

  # Environment will be loaded from terraform.tfvars
}
