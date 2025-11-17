#!/bin/bash
# Cleanup monitoring stack

set -e

RED='\033[0;31m'
YELLOW='\033[1;33m'
NC='\033[0m'

NAMESPACE="monitoring"

echo -e "${YELLOW}WARNING: This will delete the entire monitoring stack!${NC}"
echo "This includes:"
echo "  - Prometheus"
echo "  - Grafana"
echo "  - Loki"
echo "  - Promtail"
echo "  - Jaeger"
echo "  - Alertmanager"
echo "  - Node Exporter"
echo "  - cAdvisor"
echo ""
read -p "Are you sure? (yes/no): " CONFIRM

if [ "$CONFIRM" != "yes" ]; then
    echo "Cleanup cancelled"
    exit 0
fi

echo ""
echo "Deleting monitoring stack..."

# Delete deployments
kubectl delete deployment prometheus -n $NAMESPACE --ignore-not-found=true
kubectl delete deployment alertmanager -n $NAMESPACE --ignore-not-found=true
kubectl delete deployment grafana -n $NAMESPACE --ignore-not-found=true
kubectl delete deployment jaeger -n $NAMESPACE --ignore-not-found=true

# Delete StatefulSets
kubectl delete statefulset loki -n $NAMESPACE --ignore-not-found=true

# Delete DaemonSets
kubectl delete daemonset promtail -n $NAMESPACE --ignore-not-found=true
kubectl delete daemonset node-exporter -n $NAMESPACE --ignore-not-found=true
kubectl delete daemonset cadvisor -n $NAMESPACE --ignore-not-found=true

# Delete Services
kubectl delete service prometheus prometheus-external -n $NAMESPACE --ignore-not-found=true
kubectl delete service alertmanager alertmanager-external -n $NAMESPACE --ignore-not-found=true
kubectl delete service grafana grafana-external -n $NAMESPACE --ignore-not-found=true
kubectl delete service loki loki-headless -n $NAMESPACE --ignore-not-found=true
kubectl delete service jaeger-query jaeger-collector jaeger-agent jaeger-external -n $NAMESPACE --ignore-not-found=true
kubectl delete service node-exporter -n $NAMESPACE --ignore-not-found=true
kubectl delete service cadvisor -n $NAMESPACE --ignore-not-found=true

# Delete ConfigMaps
kubectl delete configmap prometheus-config -n $NAMESPACE --ignore-not-found=true
kubectl delete configmap alertmanager-config -n $NAMESPACE --ignore-not-found=true
kubectl delete configmap grafana-datasources -n $NAMESPACE --ignore-not-found=true
kubectl delete configmap grafana-dashboards -n $NAMESPACE --ignore-not-found=true
kubectl delete configmap grafana-dashboards-provider -n $NAMESPACE --ignore-not-found=true
kubectl delete configmap loki-config -n $NAMESPACE --ignore-not-found=true
kubectl delete configmap promtail-config -n $NAMESPACE --ignore-not-found=true

# Delete Secrets
kubectl delete secret grafana-secrets -n $NAMESPACE --ignore-not-found=true
kubectl delete secret alertmanager-secrets -n $NAMESPACE --ignore-not-found=true

# Delete PVCs
kubectl delete pvc prometheus-storage -n $NAMESPACE --ignore-not-found=true
kubectl delete pvc grafana-storage -n $NAMESPACE --ignore-not-found=true
kubectl delete pvc jaeger-badger-storage -n $NAMESPACE --ignore-not-found=true
kubectl delete pvc alertmanager-storage -n $NAMESPACE --ignore-not-found=true
kubectl delete pvc storage-loki-0 -n $NAMESPACE --ignore-not-found=true

# Delete RBAC
kubectl delete clusterrole prometheus promtail -n $NAMESPACE --ignore-not-found=true
kubectl delete clusterrolebinding prometheus promtail -n $NAMESPACE --ignore-not-found=true
kubectl delete serviceaccount prometheus promtail node-exporter cadvisor -n $NAMESPACE --ignore-not-found=true

# Delete ServiceMonitors (if they exist)
kubectl delete servicemonitor --all -n $NAMESPACE --ignore-not-found=true
kubectl delete servicemonitor --all -n maas-services --ignore-not-found=true

# Delete Ingresses
kubectl delete ingress grafana jaeger -n $NAMESPACE --ignore-not-found=true

echo ""
echo -e "${RED}Monitoring stack deleted${NC}"
echo ""
read -p "Delete namespace '$NAMESPACE'? (yes/no): " DELETE_NS

if [ "$DELETE_NS" == "yes" ]; then
    kubectl delete namespace $NAMESPACE
    echo "Namespace deleted"
else
    echo "Namespace preserved"
fi

echo ""
echo "Cleanup complete!"
