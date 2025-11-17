#!/bin/bash
# Test alerting by simulating failures

set -e

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

ALERT_NAME=${1:-""}
NAMESPACE="maas-services"

print_usage() {
    echo "Usage: $0 <alert-name>"
    echo ""
    echo "Available tests:"
    echo "  service-down     - Simulate service down"
    echo "  high-cpu         - Simulate high CPU usage"
    echo "  high-memory      - Simulate high memory usage"
    echo "  error-rate       - Simulate high error rate"
    echo ""
}

if [ -z "$ALERT_NAME" ]; then
    print_usage
    exit 1
fi

case $ALERT_NAME in
    service-down)
        echo -e "${YELLOW}Simulating ServiceDown alert...${NC}"
        echo "Scaling down a test service..."

        # Create a test deployment if it doesn't exist
        kubectl create deployment test-service --image=nginx -n $NAMESPACE --dry-run=client -o yaml | kubectl apply -f -

        # Add Prometheus annotations
        kubectl patch deployment test-service -n $NAMESPACE -p '{"spec":{"template":{"metadata":{"annotations":{"prometheus.io/scrape":"true","prometheus.io/port":"80"}}}}}'

        # Scale to 0
        kubectl scale deployment test-service --replicas=0 -n $NAMESPACE

        echo -e "${GREEN}Test service scaled to 0${NC}"
        echo "Wait 2-3 minutes for alert to fire"
        echo "Check Alertmanager: kubectl port-forward -n monitoring svc/alertmanager 9093:9093"
        echo ""
        echo "To cleanup: kubectl delete deployment test-service -n $NAMESPACE"
        ;;

    high-cpu)
        echo -e "${YELLOW}Simulating high CPU usage...${NC}"
        echo "Creating CPU stress pod..."

        cat <<EOF | kubectl apply -f -
apiVersion: v1
kind: Pod
metadata:
  name: cpu-stress
  namespace: $NAMESPACE
  labels:
    app: cpu-stress
  annotations:
    prometheus.io/scrape: "true"
    prometheus.io/port: "8080"
spec:
  containers:
  - name: stress
    image: polinux/stress
    resources:
      requests:
        cpu: 100m
        memory: 128Mi
      limits:
        cpu: 500m
        memory: 256Mi
    command: ["stress"]
    args: ["--cpu", "4", "--timeout", "300s"]
EOF

        echo -e "${GREEN}CPU stress pod created${NC}"
        echo "Wait 2-3 minutes for alert to fire"
        echo "Monitor: kubectl top pod cpu-stress -n $NAMESPACE"
        echo ""
        echo "To cleanup: kubectl delete pod cpu-stress -n $NAMESPACE"
        ;;

    high-memory)
        echo -e "${YELLOW}Simulating high memory usage...${NC}"
        echo "Creating memory stress pod..."

        cat <<EOF | kubectl apply -f -
apiVersion: v1
kind: Pod
metadata:
  name: memory-stress
  namespace: $NAMESPACE
  labels:
    app: memory-stress
  annotations:
    prometheus.io/scrape: "true"
    prometheus.io/port: "8080"
spec:
  containers:
  - name: stress
    image: polinux/stress
    resources:
      requests:
        cpu: 100m
        memory: 128Mi
      limits:
        cpu: 200m
        memory: 256Mi
    command: ["stress"]
    args: ["--vm", "1", "--vm-bytes", "200M", "--timeout", "300s"]
EOF

        echo -e "${GREEN}Memory stress pod created${NC}"
        echo "Wait 2-3 minutes for alert to fire"
        echo "Monitor: kubectl top pod memory-stress -n $NAMESPACE"
        echo ""
        echo "To cleanup: kubectl delete pod memory-stress -n $NAMESPACE"
        ;;

    error-rate)
        echo -e "${YELLOW}Simulating high error rate...${NC}"
        echo "This test requires a service with metrics endpoint"
        echo ""
        echo "Manual steps:"
        echo "1. Deploy a test service that exposes metrics"
        echo "2. Generate traffic that produces 5xx errors"
        echo "3. Monitor Prometheus query:"
        echo "   sum(rate(http_requests_total{status=~\"5..\"}[5m])) / sum(rate(http_requests_total[5m]))"
        ;;

    *)
        echo -e "${RED}Unknown alert: $ALERT_NAME${NC}"
        print_usage
        exit 1
        ;;
esac
