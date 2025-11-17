#!/bin/bash

###############################################################################
# MaaS Platform - Production Deployment
# Deploys the platform to production Kubernetes cluster with safety checks
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="prod"
NAMESPACE="maas-prod"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
INFRA_DIR="$(dirname "$SCRIPT_DIR")"

echo -e "${RED}========================================${NC}"
echo -e "${RED}MaaS Platform - PRODUCTION Deployment${NC}"
echo -e "${RED}========================================${NC}"

# Check prerequisites
command -v kubectl >/dev/null 2>&1 || { echo -e "${RED}kubectl not installed${NC}"; exit 1; }
command -v helm >/dev/null 2>&1 || { echo -e "${RED}Helm not installed${NC}"; exit 1; }

# Verify cluster context
CURRENT_CONTEXT=$(kubectl config current-context)
echo -e "\n${YELLOW}Current cluster context: $CURRENT_CONTEXT${NC}"

if [[ ! $CURRENT_CONTEXT =~ prod|production ]]; then
    echo -e "${RED}WARNING: Cluster context does not appear to be production${NC}"
    read -p "Are you sure this is the production cluster? (yes/no): " -r
    if [[ ! $REPLY =~ ^[Yy]es$ ]]; then
        echo -e "${RED}Deployment cancelled${NC}"
        exit 1
    fi
fi

# Triple confirmation for production
echo -e "\n${RED}╔════════════════════════════════════════╗${NC}"
echo -e "${RED}║  PRODUCTION DEPLOYMENT WARNING         ║${NC}"
echo -e "${RED}║  This will deploy to PRODUCTION        ║${NC}"
echo -e "${RED}║  Cluster: $CURRENT_CONTEXT${NC}"
echo -e "${RED}╚════════════════════════════════════════╝${NC}"

read -p "Type 'DEPLOY TO PRODUCTION' to continue: " -r
if [[ $REPLY != "DEPLOY TO PRODUCTION" ]]; then
    echo -e "${RED}Deployment cancelled${NC}"
    exit 1
fi

# Check if secrets are configured
echo -e "\n${YELLOW}Checking secrets...${NC}"
REQUIRED_SECRETS=("postgres-secrets" "redis-secrets" "rabbitmq-secrets" "jwt-secrets")
for secret in "${REQUIRED_SECRETS[@]}"; do
    if ! kubectl get secret "$secret" -n "$NAMESPACE" &> /dev/null; then
        echo -e "${RED}Secret $secret not found in namespace $NAMESPACE${NC}"
        echo -e "${YELLOW}Please create required secrets before deploying${NC}"
        exit 1
    fi
done
echo -e "${GREEN}All required secrets found${NC}"

# Backup current state
echo -e "\n${YELLOW}Creating backup of current deployment...${NC}"
kubectl get all -n "$NAMESPACE" -o yaml > "/tmp/maas-prod-backup-$(date +%Y%m%d-%H%M%S).yaml"
echo -e "${GREEN}Backup created${NC}"

# Update Helm repositories
helm repo update

# Deploy using parent chart
echo -e "\n${BLUE}Deploying MaaS Platform to PRODUCTION...${NC}"
cd "$INFRA_DIR/kubernetes/helm/maas-platform"

helm upgrade --install maas-platform . \
  -f values.yaml \
  -f values-prod.yaml \
  --namespace "$NAMESPACE" \
  --create-namespace \
  --timeout 30m \
  --wait \
  --atomic \
  --cleanup-on-fail

# Verify deployment
echo -e "\n${YELLOW}Verifying deployment...${NC}"
kubectl rollout status deployment -n "$NAMESPACE" --timeout=10m

# Health checks
echo -e "\n${YELLOW}Running health checks...${NC}"
sleep 30
PODS_NOT_READY=$(kubectl get pods -n "$NAMESPACE" --field-selector=status.phase!=Running --no-headers 2>/dev/null | wc -l)

if [ "$PODS_NOT_READY" -gt 0 ]; then
    echo -e "${RED}Warning: $PODS_NOT_READY pods are not in Running state${NC}"
    kubectl get pods -n "$NAMESPACE"
else
    echo -e "${GREEN}All pods are running${NC}"
fi

echo -e "\n${GREEN}========================================${NC}"
echo -e "${GREEN}PRODUCTION Deployment Complete!${NC}"
echo -e "${GREEN}========================================${NC}"

echo -e "\n${BLUE}Deployment Status:${NC}"
kubectl get pods -n "$NAMESPACE"

echo -e "\n${YELLOW}Monitor the deployment:${NC}"
echo -e "  ${GREEN}kubectl logs -f deployment/user-service -n $NAMESPACE${NC}"
echo -e "  ${GREEN}kubectl get events -n $NAMESPACE --sort-by='.lastTimestamp'${NC}"

echo -e "\n${GREEN}Production deployment completed successfully!${NC}\n"
