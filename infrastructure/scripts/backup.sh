#!/bin/bash

###############################################################################
# MaaS Platform - Backup Script
# Creates backups of PostgreSQL databases and Kubernetes resources
###############################################################################

set -e

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m'

ENVIRONMENT="${1:-dev}"
NAMESPACE="maas-$ENVIRONMENT"
BACKUP_DIR="/backups/maas-$ENVIRONMENT"
TIMESTAMP=$(date +%Y%m%d-%H%M%S)

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}MaaS Platform - Backup${NC}"
echo -e "${BLUE}Environment: $ENVIRONMENT${NC}"
echo -e "${BLUE}========================================${NC}"

# Create backup directory
mkdir -p "$BACKUP_DIR/$TIMESTAMP"

# Backup PostgreSQL
echo -e "\n${YELLOW}Backing up PostgreSQL databases...${NC}"

POSTGRES_POD=$(kubectl get pod -n "$NAMESPACE" -l app.kubernetes.io/name=postgresql -o jsonpath="{.items[0].metadata.name}")

if [ -z "$POSTGRES_POD" ]; then
    echo -e "${RED}PostgreSQL pod not found${NC}"
    exit 1
fi

DATABASES=("maas_users" "maas_fleet" "maas_routing" "maas_booking" "maas_payment" "maas_notification" "maas_analytics" "maas_integration")

for db in "${DATABASES[@]}"; do
    echo -e "${BLUE}Backing up $db...${NC}"
    kubectl exec -n "$NAMESPACE" "$POSTGRES_POD" -- pg_dump -U maas_admin "$db" | gzip > "$BACKUP_DIR/$TIMESTAMP/$db.sql.gz"
    echo -e "${GREEN}$db backed up${NC}"
done

# Backup Kubernetes resources
echo -e "\n${YELLOW}Backing up Kubernetes resources...${NC}"
kubectl get all,configmaps,secrets,pvc,ingress -n "$NAMESPACE" -o yaml > "$BACKUP_DIR/$TIMESTAMP/kubernetes-resources.yaml"

# Backup Helm releases
echo -e "\n${YELLOW}Backing up Helm releases...${NC}"
helm list -n "$NAMESPACE" -o yaml > "$BACKUP_DIR/$TIMESTAMP/helm-releases.yaml"

# Create backup manifest
cat > "$BACKUP_DIR/$TIMESTAMP/MANIFEST" << EOF
MaaS Platform Backup
Environment: $ENVIRONMENT
Namespace: $NAMESPACE
Timestamp: $TIMESTAMP
Date: $(date)

Contents:
- PostgreSQL databases (compressed)
- Kubernetes resources
- Helm releases

Databases:
$(for db in "${DATABASES[@]}"; do echo "  - $db"; done)
EOF

# Calculate size
BACKUP_SIZE=$(du -sh "$BACKUP_DIR/$TIMESTAMP" | cut -f1)

echo -e "\n${GREEN}========================================${NC}"
echo -e "${GREEN}Backup Complete!${NC}"
echo -e "${GREEN}========================================${NC}"
echo -e "${BLUE}Location:${NC} $BACKUP_DIR/$TIMESTAMP"
echo -e "${BLUE}Size:${NC} $BACKUP_SIZE"
echo -e "\n${YELLOW}To restore this backup:${NC}"
echo -e "  ${GREEN}./restore.sh $ENVIRONMENT $TIMESTAMP${NC}\n"
