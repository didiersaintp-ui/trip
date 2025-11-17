# Development Environment - Terraform Configuration

terraform {
  backend "local" {
    path = "terraform-dev.tfstate"
  }
}

# Use parent module
module "maas_platform" {
  source = "../../"

  # Environment will be loaded from terraform.tfvars
}
