#!/bin/bash
# MaaS Platform - Monitoring Stack Setup Script
# This script deploys the complete observability stack

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Configuration
NAMESPACE_MONITORING="monitoring"
NAMESPACE_SERVICES="maas-services"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BASE_DIR="$(dirname "$SCRIPT_DIR")"

echo -e "${GREEN}========================================${NC}"
echo -e "${GREEN}MaaS Monitoring Stack Setup${NC}"
echo -e "${GREEN}========================================${NC}"
echo ""

# Function to print status messages
print_status() {
    echo -e "${GREEN}[✓]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[!]${NC} $1"
}

print_error() {
    echo -e "${RED}[✗]${NC} $1"
}

# Check prerequisites
echo "Checking prerequisites..."

if ! command -v kubectl &> /dev/null; then
    print_error "kubectl not found. Please install kubectl."
    exit 1
fi
print_status "kubectl found"

if ! kubectl cluster-info &> /dev/null; then
    print_error "Unable to connect to Kubernetes cluster"
    exit 1
fi
print_status "Connected to Kubernetes cluster"

# Create namespaces
echo ""
echo "Creating namespaces..."
kubectl create namespace $NAMESPACE_MONITORING --dry-run=client -o yaml | kubectl apply -f -
print_status "Namespace $NAMESPACE_MONITORING created/verified"

kubectl create namespace $NAMESPACE_SERVICES --dry-run=client -o yaml | kubectl apply -f -
print_status "Namespace $NAMESPACE_SERVICES created/verified"

# Deploy Prometheus
echo ""
echo "Deploying Prometheus..."

# Create ConfigMaps
kubectl create configmap prometheus-config \
    --from-file="$BASE_DIR/prometheus/prometheus.yml" \
    --from-file="$BASE_DIR/prometheus/alerts.yml" \
    --from-file="$BASE_DIR/prometheus/recording-rules.yml" \
    -n $NAMESPACE_MONITORING \
    --dry-run=client -o yaml | kubectl apply -f -
print_status "Prometheus ConfigMap created"

# Apply RBAC
kubectl apply -f "$BASE_DIR/prometheus/prometheus-rbac.yaml"
print_status "Prometheus RBAC applied"

# Deploy Prometheus
kubectl apply -f "$BASE_DIR/prometheus/prometheus-deployment.yaml"
kubectl apply -f "$BASE_DIR/prometheus/prometheus-service.yaml"
print_status "Prometheus deployed"

# Deploy Alertmanager
echo ""
echo "Deploying Alertmanager..."

kubectl create configmap alertmanager-config \
    --from-file="$BASE_DIR/alertmanager/alertmanager.yml" \
    -n $NAMESPACE_MONITORING \
    --dry-run=client -o yaml | kubectl apply -f -
print_status "Alertmanager ConfigMap created"

kubectl apply -f "$BASE_DIR/alertmanager/alertmanager-deployment.yaml"
print_status "Alertmanager deployed"

# Deploy Node Exporter
echo ""
echo "Deploying Node Exporter..."
kubectl apply -f "$BASE_DIR/node-exporter-daemonset.yaml"
print_status "Node Exporter deployed"

# Deploy cAdvisor
echo ""
echo "Deploying cAdvisor..."
kubectl apply -f "$BASE_DIR/cadvisor-daemonset.yaml"
print_status "cAdvisor deployed"

# Deploy Loki
echo ""
echo "Deploying Loki..."

kubectl create configmap loki-config \
    --from-file="$BASE_DIR/loki/loki-config.yaml" \
    -n $NAMESPACE_MONITORING \
    --dry-run=client -o yaml | kubectl apply -f -
print_status "Loki ConfigMap created"

kubectl apply -f "$BASE_DIR/loki/loki-deployment.yaml"
print_status "Loki deployed"

# Deploy Promtail
echo ""
echo "Deploying Promtail..."

kubectl create configmap promtail-config \
    --from-file="$BASE_DIR/loki/promtail-config.yaml" \
    -n $NAMESPACE_MONITORING \
    --dry-run=client -o yaml | kubectl apply -f -
print_status "Promtail ConfigMap created"

kubectl apply -f "$BASE_DIR/loki/promtail-daemonset.yaml"
print_status "Promtail deployed"

# Deploy Jaeger
echo ""
echo "Deploying Jaeger..."
kubectl apply -f "$BASE_DIR/jaeger/jaeger-all-in-one.yaml"
kubectl apply -f "$BASE_DIR/jaeger/jaeger-service.yaml"
print_status "Jaeger deployed"

# Deploy Grafana
echo ""
echo "Deploying Grafana..."

kubectl create configmap grafana-datasources \
    --from-file="$BASE_DIR/grafana/datasources/datasources.yaml" \
    -n $NAMESPACE_MONITORING \
    --dry-run=client -o yaml | kubectl apply -f -
print_status "Grafana datasources ConfigMap created"

kubectl create configmap grafana-dashboards \
    --from-file="$BASE_DIR/grafana/dashboards/" \
    -n $NAMESPACE_MONITORING \
    --dry-run=client -o yaml | kubectl apply -f -
print_status "Grafana dashboards ConfigMap created"

kubectl apply -f "$BASE_DIR/grafana/grafana-deployment.yaml"
kubectl apply -f "$BASE_DIR/grafana/grafana-service.yaml"
print_status "Grafana deployed"

# Deploy ServiceMonitors (if Prometheus Operator is installed)
echo ""
echo "Deploying ServiceMonitors (if Prometheus Operator is available)..."
if kubectl get crd servicemonitors.monitoring.coreos.com &> /dev/null; then
    kubectl apply -f "$BASE_DIR/servicemonitors/maas-services-servicemonitor.yaml"
    kubectl apply -f "$BASE_DIR/servicemonitors/infrastructure-servicemonitor.yaml"
    print_status "ServiceMonitors deployed"
else
    print_warning "Prometheus Operator not found, skipping ServiceMonitors"
fi

# Wait for deployments
echo ""
echo "Waiting for deployments to be ready..."

wait_for_deployment() {
    local namespace=$1
    local deployment=$2
    echo -n "  Waiting for $deployment..."
    kubectl wait --for=condition=available --timeout=300s deployment/$deployment -n $namespace > /dev/null 2>&1
    if [ $? -eq 0 ]; then
        echo -e " ${GREEN}✓${NC}"
    else
        echo -e " ${RED}✗${NC}"
        print_warning "$deployment may not be ready. Check with: kubectl get pods -n $namespace"
    fi
}

wait_for_deployment $NAMESPACE_MONITORING prometheus
wait_for_deployment $NAMESPACE_MONITORING alertmanager
wait_for_deployment $NAMESPACE_MONITORING grafana
# Loki and Jaeger are StatefulSets, wait differently
echo -n "  Waiting for loki..."
kubectl wait --for=condition=ready --timeout=300s pod -l app=loki -n $NAMESPACE_MONITORING > /dev/null 2>&1 && echo -e " ${GREEN}✓${NC}" || echo -e " ${RED}✗${NC}"
echo -n "  Waiting for jaeger..."
kubectl wait --for=condition=ready --timeout=300s pod -l app=jaeger -n $NAMESPACE_MONITORING > /dev/null 2>&1 && echo -e " ${GREEN}✓${NC}" || echo -e " ${RED}✗${NC}"

# Display access information
echo ""
echo -e "${GREEN}========================================${NC}"
echo -e "${GREEN}Deployment Complete!${NC}"
echo -e "${GREEN}========================================${NC}"
echo ""
echo "Access your monitoring stack:"
echo ""
echo "1. Grafana:"
echo "   kubectl port-forward -n $NAMESPACE_MONITORING svc/grafana 3000:3000"
echo "   URL: http://localhost:3000"
echo "   Credentials: admin / changeme123!"
echo ""
echo "2. Prometheus:"
echo "   kubectl port-forward -n $NAMESPACE_MONITORING svc/prometheus 9090:9090"
echo "   URL: http://localhost:9090"
echo ""
echo "3. Jaeger:"
echo "   kubectl port-forward -n $NAMESPACE_MONITORING svc/jaeger-query 16686:16686"
echo "   URL: http://localhost:16686"
echo ""
echo "4. Alertmanager:"
echo "   kubectl port-forward -n $NAMESPACE_MONITORING svc/alertmanager 9093:9093"
echo "   URL: http://localhost:9093"
echo ""
echo "Or use the convenience scripts in scripts/ directory:"
echo "  ./scripts/port-forward-grafana.sh"
echo "  ./scripts/port-forward-prometheus.sh"
echo "  ./scripts/port-forward-jaeger.sh"
echo ""
echo "Documentation:"
echo "  - Monitoring Guide: docs/MONITORING.md"
echo "  - Alerting Guide: docs/ALERTING.md"
echo "  - Runbooks: docs/RUNBOOKS.md"
echo "  - Dashboards: docs/DASHBOARDS.md"
echo ""
print_status "Setup complete!"
