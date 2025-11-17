#!/bin/bash
# Check health of monitoring stack

NAMESPACE="monitoring"

GREEN='\033[0;32m'
RED='\033[0;31m'
YELLOW='\033[1;33m'
NC='\033[0m'

print_header() {
    echo ""
    echo "======================================"
    echo "$1"
    echo "======================================"
}

check_deployment() {
    local name=$1
    local replicas=$(kubectl get deployment $name -n $NAMESPACE -o jsonpath='{.status.replicas}' 2>/dev/null)
    local ready=$(kubectl get deployment $name -n $NAMESPACE -o jsonpath='{.status.readyReplicas}' 2>/dev/null)

    if [ -z "$replicas" ]; then
        echo -e "${YELLOW}  $name: NOT FOUND${NC}"
    elif [ "$replicas" == "$ready" ]; then
        echo -e "${GREEN}  $name: OK ($ready/$replicas ready)${NC}"
    else
        echo -e "${RED}  $name: DEGRADED ($ready/$replicas ready)${NC}"
    fi
}

check_statefulset() {
    local name=$1
    local replicas=$(kubectl get statefulset $name -n $NAMESPACE -o jsonpath='{.status.replicas}' 2>/dev/null)
    local ready=$(kubectl get statefulset $name -n $NAMESPACE -o jsonpath='{.status.readyReplicas}' 2>/dev/null)

    if [ -z "$replicas" ]; then
        echo -e "${YELLOW}  $name: NOT FOUND${NC}"
    elif [ "$replicas" == "$ready" ]; then
        echo -e "${GREEN}  $name: OK ($ready/$replicas ready)${NC}"
    else
        echo -e "${RED}  $name: DEGRADED ($ready/$replicas ready)${NC}"
    fi
}

check_daemonset() {
    local name=$1
    local desired=$(kubectl get daemonset $name -n $NAMESPACE -o jsonpath='{.status.desiredNumberScheduled}' 2>/dev/null)
    local ready=$(kubectl get daemonset $name -n $NAMESPACE -o jsonpath='{.status.numberReady}' 2>/dev/null)

    if [ -z "$desired" ]; then
        echo -e "${YELLOW}  $name: NOT FOUND${NC}"
    elif [ "$desired" == "$ready" ]; then
        echo -e "${GREEN}  $name: OK ($ready/$desired ready)${NC}"
    else
        echo -e "${RED}  $name: DEGRADED ($ready/$desired ready)${NC}"
    fi
}

print_header "Monitoring Stack Health Check"

print_header "Deployments"
check_deployment "prometheus"
check_deployment "alertmanager"
check_deployment "grafana"
check_deployment "jaeger"

print_header "StatefulSets"
check_statefulset "loki"

print_header "DaemonSets"
check_daemonset "promtail"
check_daemonset "node-exporter"
check_daemonset "cadvisor"

print_header "Persistent Volumes"
kubectl get pvc -n $NAMESPACE 2>/dev/null | tail -n +2 | while read line; do
    name=$(echo $line | awk '{print $1}')
    status=$(echo $line | awk '{print $2}')
    if [ "$status" == "Bound" ]; then
        echo -e "${GREEN}  $name: $status${NC}"
    else
        echo -e "${RED}  $name: $status${NC}"
    fi
done

print_header "Services"
kubectl get svc -n $NAMESPACE -o custom-columns=NAME:.metadata.name,TYPE:.spec.type,CLUSTER-IP:.spec.clusterIP,PORT:.spec.ports[0].port 2>/dev/null | tail -n +2

print_header "Pod Status"
kubectl get pods -n $NAMESPACE -o wide 2>/dev/null

echo ""
echo "To get detailed information about a component:"
echo "  kubectl describe pod <pod-name> -n $NAMESPACE"
echo "  kubectl logs <pod-name> -n $NAMESPACE"
