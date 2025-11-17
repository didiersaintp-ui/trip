# Staging Environment - Terraform Configuration

terraform {
  # Uncomment and configure for remote state
  # backend "s3" {
  #   bucket         = "maas-terraform-state-staging"
  #   key            = "staging/terraform.tfstate"
  #   region         = "eu-west-1"
  #   encrypt        = true
  #   dynamodb_table = "maas-terraform-locks-staging"
  # }

  backend "local" {
    path = "terraform-staging.tfstate"
  }
}

# Use parent module
module "maas_platform" {
  source = "../../"

  # Environment will be loaded from terraform.tfvars
}
