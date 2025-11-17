#!/bin/bash

###############################################################################
# MaaS Platform - Restore Script
# Restores PostgreSQL databases from backup
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="${1:-dev}"
BACKUP_TIMESTAMP="${2}"
NAMESPACE="maas-$ENVIRONMENT"
BACKUP_DIR="/backups/maas-$ENVIRONMENT"

if [ -z "$BACKUP_TIMESTAMP" ]; then
    echo -e "${RED}Usage: ./restore.sh <environment> <backup-timestamp>${NC}"
    echo -e "\nAvailable backups:"
    ls -1 "$BACKUP_DIR" 2>/dev/null || echo "No backups found"
    exit 1
fi

RESTORE_FROM="$BACKUP_DIR/$BACKUP_TIMESTAMP"

if [ ! -d "$RESTORE_FROM" ]; then
    echo -e "${RED}Backup not found: $RESTORE_FROM${NC}"
    exit 1
fi

echo -e "${RED}========================================${NC}"
echo -e "${RED}MaaS Platform - RESTORE${NC}"
echo -e "${RED}Environment: $ENVIRONMENT${NC}"
echo -e "${RED}Backup: $BACKUP_TIMESTAMP${NC}"
echo -e "${RED}========================================${NC}"

# Confirmation
echo -e "\n${RED}WARNING: This will OVERWRITE existing databases${NC}"
read -p "Type 'RESTORE' to continue: " -r
if [[ $REPLY != "RESTORE" ]]; then
    echo -e "${RED}Restore cancelled${NC}"
    exit 1
fi

POSTGRES_POD=$(kubectl get pod -n "$NAMESPACE" -l app.kubernetes.io/name=postgresql -o jsonpath="{.items[0].metadata.name}")

if [ -z "$POSTGRES_POD" ]; then
    echo -e "${RED}PostgreSQL pod not found${NC}"
    exit 1
fi

DATABASES=("maas_users" "maas_fleet" "maas_routing" "maas_booking" "maas_payment" "maas_notification" "maas_analytics" "maas_integration")

for db in "${DATABASES[@]}"; do
    BACKUP_FILE="$RESTORE_FROM/$db.sql.gz"

    if [ ! -f "$BACKUP_FILE" ]; then
        echo -e "${YELLOW}Skipping $db - backup file not found${NC}"
        continue
    fi

    echo -e "\n${BLUE}Restoring $db...${NC}"

    # Drop and recreate database
    kubectl exec -n "$NAMESPACE" "$POSTGRES_POD" -- psql -U maas_admin -c "DROP DATABASE IF EXISTS $db;"
    kubectl exec -n "$NAMESPACE" "$POSTGRES_POD" -- psql -U maas_admin -c "CREATE DATABASE $db;"

    # Restore from backup
    gunzip -c "$BACKUP_FILE" | kubectl exec -i -n "$NAMESPACE" "$POSTGRES_POD" -- psql -U maas_admin "$db"

    echo -e "${GREEN}$db restored${NC}"
done

echo -e "\n${GREEN}========================================${NC}"
echo -e "${GREEN}Restore Complete!${NC}"
echo -e "${GREEN}========================================${NC}\n"
