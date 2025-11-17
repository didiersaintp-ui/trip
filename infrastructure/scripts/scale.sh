#!/bin/bash

###############################################################################
# MaaS Platform - Scale Script
# Scales Kubernetes deployments up or down
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="${1:-dev}"
SERVICE="${2}"
REPLICAS="${3}"
NAMESPACE="maas-$ENVIRONMENT"

if [ -z "$SERVICE" ] || [ -z "$REPLICAS" ]; then
    echo -e "${RED}Usage: ./scale.sh <environment> <service> <replicas>${NC}"
    echo -e "\nAvailable services:"
    echo -e "  - user-service"
    echo -e "  - fleet-service"
    echo -e "  - routing-service"
    echo -e "  - booking-service"
    echo -e "  - payment-service"
    echo -e "  - notification-service"
    echo -e "  - analytics-service"
    echo -e "  - integration-service"
    echo -e "  - all (scales all services)"
    exit 1
fi

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}Scaling Service${NC}"
echo -e "${BLUE}Environment: $ENVIRONMENT${NC}"
echo -e "${BLUE}Service: $SERVICE${NC}"
echo -e "${BLUE}Replicas: $REPLICAS${NC}"
echo -e "${BLUE}========================================${NC}"

if [ "$SERVICE" == "all" ]; then
    SERVICES=("user-service" "fleet-service" "routing-service" "booking-service" "payment-service" "notification-service" "analytics-service" "integration-service")

    for svc in "${SERVICES[@]}"; do
        echo -e "\n${YELLOW}Scaling $svc to $REPLICAS replicas...${NC}"
        kubectl scale deployment "$svc" --replicas="$REPLICAS" -n "$NAMESPACE"
    done
else
    kubectl scale deployment "$SERVICE" --replicas="$REPLICAS" -n "$NAMESPACE"
fi

echo -e "\n${YELLOW}Waiting for rollout...${NC}"
sleep 5

if [ "$SERVICE" == "all" ]; then
    for svc in "${SERVICES[@]}"; do
        kubectl rollout status deployment "$svc" -n "$NAMESPACE"
    done
else
    kubectl rollout status deployment "$SERVICE" -n "$NAMESPACE"
fi

echo -e "\n${GREEN}Scaling complete!${NC}"
echo -e "\n${BLUE}Current status:${NC}"
kubectl get pods -n "$NAMESPACE" | grep "$SERVICE"

echo ""
