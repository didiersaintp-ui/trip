#!/bin/bash

###############################################################################
# MaaS Platform - Database Migrations
# Runs EF Core migrations for all microservices
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="${1:-local}"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$(dirname "$SCRIPT_DIR")")"
SRC_DIR="$PROJECT_ROOT/src/Services"

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}Database Migrations - $ENVIRONMENT${NC}"
echo -e "${BLUE}========================================${NC}"

# Check if dotnet is installed
command -v dotnet >/dev/null 2>&1 || { echo -e "${RED}dotnet CLI not installed${NC}"; exit 1; }

# Services with databases
SERVICES=(
  "UserService"
  "FleetService"
  "RoutingService"
  "BookingService"
  "PaymentService"
  "NotificationService"
  "AnalyticsService"
  "IntegrationService"
)

# Run migrations for each service
for service in "${SERVICES[@]}"; do
    SERVICE_DIR="$SRC_DIR/$service"

    if [ ! -d "$SERVICE_DIR" ]; then
        echo -e "${YELLOW}Skipping $service - directory not found${NC}"
        continue
    fi

    echo -e "\n${BLUE}Migrating $service...${NC}"

    cd "$SERVICE_DIR"

    # Check if migrations exist
    if [ ! -d "Migrations" ] && [ ! -d "Data/Migrations" ]; then
        echo -e "${YELLOW}No migrations found for $service${NC}"
        continue
    fi

    # Run migration
    if dotnet ef database update --verbose 2>&1 | tee /tmp/migration-$service.log; then
        echo -e "${GREEN}$service migration completed${NC}"
    else
        echo -e "${RED}$service migration failed - check /tmp/migration-$service.log${NC}"
        exit 1
    fi
done

echo -e "\n${GREEN}========================================${NC}"
echo -e "${GREEN}All migrations completed successfully!${NC}"
echo -e "${GREEN}========================================${NC}\n"
