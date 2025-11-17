terraform {
  required_version = ">= 1.5.0"

  required_providers {
    # Kubernetes provider for managing K8s resources
    kubernetes = {
      source  = "hashicorp/kubernetes"
      version = "~> 2.24"
    }

    # Helm provider for deploying Helm charts
    helm = {
      source  = "hashicorp/helm"
      version = "~> 2.12"
    }

    # Random provider for generating passwords
    random = {
      source  = "hashicorp/random"
      version = "~> 3.6"
    }

    # TLS provider for generating certificates
    tls = {
      source  = "hashicorp/tls"
      version = "~> 4.0"
    }

    # Cloud provider - uncomment based on your choice

    # Scaleway
    # scaleway = {
    #   source  = "scaleway/scaleway"
    #   version = "~> 2.34"
    # }

    # AWS
    # aws = {
    #   source  = "hashicorp/aws"
    #   version = "~> 5.31"
    # }

    # Google Cloud
    # google = {
    #   source  = "hashicorp/google"
    #   version = "~> 5.10"
    # }

    # Azure
    # azurerm = {
    #   source  = "hashicorp/azurerm"
    #   version = "~> 3.84"
    # }

    # OVH
    # ovh = {
    #   source  = "ovh/ovh"
    #   version = "~> 0.36"
    # }
  }

  # Backend configuration - store state in S3/GCS/Azure Blob
  # backend "s3" {
  #   bucket         = "maas-terraform-state"
  #   key            = "platform/terraform.tfstate"
  #   region         = "eu-west-1"
  #   encrypt        = true
  #   dynamodb_table = "maas-terraform-locks"
  # }
}
