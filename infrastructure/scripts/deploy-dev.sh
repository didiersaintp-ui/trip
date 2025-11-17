#!/bin/bash

###############################################################################
# MaaS Platform - Development Deployment
# Deploys the platform to development Kubernetes cluster
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="dev"
NAMESPACE="maas-dev"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
INFRA_DIR="$(dirname "$SCRIPT_DIR")"
PROJECT_ROOT="$(dirname "$INFRA_DIR")"

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}MaaS Platform - Dev Deployment${NC}"
echo -e "${BLUE}========================================${NC}"

# Check prerequisites
echo -e "\n${YELLOW}Checking prerequisites...${NC}"
command -v kubectl >/dev/null 2>&1 || { echo -e "${RED}kubectl is not installed${NC}"; exit 1; }
command -v helm >/dev/null 2>&1 || { echo -e "${RED}Helm is not installed${NC}"; exit 1; }

# Check cluster connectivity
if ! kubectl cluster-info &> /dev/null; then
    echo -e "${RED}Cannot connect to Kubernetes cluster${NC}"
    exit 1
fi

echo -e "${GREEN}Connected to cluster: $(kubectl config current-context)${NC}"

# Create namespace
echo -e "\n${YELLOW}Creating namespace...${NC}"
kubectl create namespace "$NAMESPACE" --dry-run=client -o yaml | kubectl apply -f -

# Add Helm repositories
echo -e "\n${YELLOW}Adding Helm repositories...${NC}"
helm repo add bitnami https://charts.bitnami.com/bitnami
helm repo add prometheus-community https://prometheus-community.github.io/helm-charts
helm repo add grafana https://grafana.github.io/helm-charts
helm repo add jaegertracing https://jaegertracing.github.io/helm-charts
helm repo update

# Deploy infrastructure
echo -e "\n${BLUE}Deploying infrastructure...${NC}"

# PostgreSQL
echo -e "${YELLOW}Deploying PostgreSQL...${NC}"
helm upgrade --install postgres bitnami/postgresql \
  -f "$INFRA_DIR/kubernetes/helm/infrastructure/postgresql/values.yaml" \
  --namespace "$NAMESPACE" \
  --set auth.password="dev-postgres-password" \
  --set primary.resources.limits.memory="2Gi" \
  --set readReplicas.replicaCount=1

# Redis
echo -e "${YELLOW}Deploying Redis...${NC}"
helm upgrade --install redis bitnami/redis \
  -f "$INFRA_DIR/kubernetes/helm/infrastructure/redis/values.yaml" \
  --namespace "$NAMESPACE" \
  --set auth.password="dev-redis-password" \
  --set replica.replicaCount=1

# RabbitMQ
echo -e "${YELLOW}Deploying RabbitMQ...${NC}"
helm upgrade --install rabbitmq bitnami/rabbitmq \
  -f "$INFRA_DIR/kubernetes/helm/infrastructure/rabbitmq/values.yaml" \
  --namespace "$NAMESPACE" \
  --set auth.password="dev-rabbitmq-password" \
  --set replicaCount=1

# Wait for infrastructure
echo -e "\n${YELLOW}Waiting for infrastructure to be ready...${NC}"
kubectl wait --for=condition=ready pod -l app.kubernetes.io/name=postgresql -n "$NAMESPACE" --timeout=300s
kubectl wait --for=condition=ready pod -l app.kubernetes.io/name=redis -n "$NAMESPACE" --timeout=300s
kubectl wait --for=condition=ready pod -l app.kubernetes.io/name=rabbitmq -n "$NAMESPACE" --timeout=300s

# Run database migrations
echo -e "\n${YELLOW}Running database migrations...${NC}"
bash "$SCRIPT_DIR/migrate-databases.sh" "$ENVIRONMENT"

# Deploy monitoring stack
echo -e "\n${BLUE}Deploying monitoring stack...${NC}"
helm upgrade --install prometheus prometheus-community/kube-prometheus-stack \
  -f "$INFRA_DIR/kubernetes/helm/infrastructure/monitoring/prometheus-values.yaml" \
  --namespace "$NAMESPACE" \
  --set grafana.adminPassword="admin" \
  --set prometheus.prometheusSpec.replicas=1

# Deploy microservices
echo -e "\n${BLUE}Deploying microservices...${NC}"

SERVICES=("user-service" "fleet-service" "routing-service" "booking-service" "payment-service" "notification-service" "analytics-service" "integration-service")

for service in "${SERVICES[@]}"; do
    echo -e "${YELLOW}Deploying $service...${NC}"
    helm upgrade --install "$service" "$INFRA_DIR/kubernetes/helm/charts/$service" \
      --namespace "$NAMESPACE" \
      --set image.tag="latest" \
      --set replicaCount=1 \
      --set autoscaling.enabled=false \
      --set secrets.database.password="dev-postgres-password" \
      --set secrets.redis.password="dev-redis-password" \
      --set secrets.rabbitmq.password="dev-rabbitmq-password"
done

# Wait for deployments
echo -e "\n${YELLOW}Waiting for deployments to be ready...${NC}"
kubectl wait --for=condition=available deployment --all -n "$NAMESPACE" --timeout=300s

# Display deployment status
echo -e "\n${GREEN}========================================${NC}"
echo -e "${GREEN}Deployment Complete!${NC}"
echo -e "${GREEN}========================================${NC}"

echo -e "\n${BLUE}Deployment Status:${NC}"
kubectl get pods -n "$NAMESPACE"

echo -e "\n${BLUE}Services:${NC}"
kubectl get svc -n "$NAMESPACE"

echo -e "\n${YELLOW}Access services:${NC}"
echo -e "  ${GREEN}kubectl port-forward -n $NAMESPACE svc/user-service 5001:80${NC}"
echo -e "  ${GREEN}kubectl port-forward -n $NAMESPACE svc/grafana 3000:80${NC}"

echo -e "\n${GREEN}Deployment to $ENVIRONMENT completed successfully!${NC}\n"
