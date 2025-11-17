#!/bin/bash

###############################################################################
# MaaS Platform - Staging Deployment
# Deploys the platform to staging Kubernetes cluster
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="staging"
NAMESPACE="maas-staging"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
INFRA_DIR="$(dirname "$SCRIPT_DIR")"

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}MaaS Platform - Staging Deployment${NC}"
echo -e "${BLUE}========================================${NC}"

# Check prerequisites
command -v kubectl >/dev/null 2>&1 || { echo -e "${RED}kubectl not installed${NC}"; exit 1; }
command -v helm >/dev/null 2>&1 || { echo -e "${RED}Helm not installed${NC}"; exit 1; }

# Confirm deployment
echo -e "\n${YELLOW}You are about to deploy to STAGING environment${NC}"
read -p "Are you sure? (yes/no): " -r
if [[ ! $REPLY =~ ^[Yy]es$ ]]; then
    echo -e "${RED}Deployment cancelled${NC}"
    exit 1
fi

# Create namespace
kubectl create namespace "$NAMESPACE" --dry-run=client -o yaml | kubectl apply -f -

# Add Helm repositories
helm repo add bitnami https://charts.bitnami.com/bitnami
helm repo add prometheus-community https://prometheus-community.github.io/helm-charts
helm repo add grafana https://grafana.github.io/helm-charts
helm repo update

# Deploy using parent chart
echo -e "\n${BLUE}Deploying MaaS Platform...${NC}"
cd "$INFRA_DIR/kubernetes/helm/maas-platform"

helm upgrade --install maas-platform . \
  -f values.yaml \
  -f values-staging.yaml \
  --namespace "$NAMESPACE" \
  --create-namespace \
  --timeout 20m \
  --wait

echo -e "\n${GREEN}Deployment to $ENVIRONMENT completed!${NC}\n"
