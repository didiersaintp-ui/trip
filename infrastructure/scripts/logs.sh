#!/bin/bash

###############################################################################
# MaaS Platform - Logs Script
# Retrieves and aggregates logs from Kubernetes pods
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="${1:-dev}"
SERVICE="${2:-all}"
LINES="${3:-100}"
FOLLOW="${4:-false}"
NAMESPACE="maas-$ENVIRONMENT"

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}MaaS Platform - Logs${NC}"
echo -e "${BLUE}Environment: $ENVIRONMENT${NC}"
echo -e "${BLUE}Service: $SERVICE${NC}"
echo -e "${BLUE}========================================${NC}\n"

if [ "$SERVICE" == "all" ]; then
    SERVICES=("user-service" "fleet-service" "routing-service" "booking-service" "payment-service" "notification-service" "analytics-service" "integration-service")

    if [ "$FOLLOW" == "true" ]; then
        echo -e "${YELLOW}Following logs from all services...${NC}"
        kubectl logs -f -l app.kubernetes.io/part-of=maas-platform --tail="$LINES" -n "$NAMESPACE"
    else
        for svc in "${SERVICES[@]}"; do
            echo -e "\n${BLUE}=== $svc ===${NC}"
            kubectl logs -l app.kubernetes.io/name="$svc" --tail="$LINES" -n "$NAMESPACE" 2>/dev/null || echo -e "${YELLOW}No logs found${NC}"
        done
    fi
else
    if [ "$FOLLOW" == "true" ]; then
        echo -e "${YELLOW}Following logs from $SERVICE...${NC}"
        kubectl logs -f -l app.kubernetes.io/name="$SERVICE" --tail="$LINES" -n "$NAMESPACE"
    else
        kubectl logs -l app.kubernetes.io/name="$SERVICE" --tail="$LINES" -n "$NAMESPACE"
    fi
fi

echo ""
