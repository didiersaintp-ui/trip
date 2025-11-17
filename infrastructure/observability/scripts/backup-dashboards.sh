#!/bin/bash
# Backup all Grafana dashboards to JSON files

set -e

NAMESPACE="monitoring"
BACKUP_DIR="./dashboard-backups/$(date +%Y%m%d-%H%M%S)"
GRAFANA_URL="http://localhost:3000"
ADMIN_USER="admin"
ADMIN_PASS="changeme123!"

GREEN='\033[0;32m'
NC='\033[0m'

echo "Grafana Dashboard Backup Tool"
echo "=============================="
echo ""

# Create backup directory
mkdir -p "$BACKUP_DIR"

# Port-forward Grafana if not already running
if ! curl -s "$GRAFANA_URL/api/health" > /dev/null 2>&1; then
    echo "Starting port-forward to Grafana..."
    kubectl port-forward -n $NAMESPACE svc/grafana 3000:3000 > /dev/null 2>&1 &
    PF_PID=$!
    sleep 3
else
    PF_PID=""
fi

# Get all dashboard UIDs
echo "Fetching dashboard list..."
DASHBOARD_UIDS=$(curl -s -u "$ADMIN_USER:$ADMIN_PASS" "$GRAFANA_URL/api/search?type=dash-db" | jq -r '.[].uid')

if [ -z "$DASHBOARD_UIDS" ]; then
    echo "No dashboards found or unable to connect to Grafana"
    [ ! -z "$PF_PID" ] && kill $PF_PID
    exit 1
fi

# Export each dashboard
COUNT=0
for UID in $DASHBOARD_UIDS; do
    echo "Exporting dashboard: $UID"
    DASHBOARD_JSON=$(curl -s -u "$ADMIN_USER:$ADMIN_PASS" "$GRAFANA_URL/api/dashboards/uid/$UID")
    TITLE=$(echo "$DASHBOARD_JSON" | jq -r '.dashboard.title' | sed 's/[^a-zA-Z0-9]/-/g')
    FILENAME="$BACKUP_DIR/${UID}_${TITLE}.json"

    echo "$DASHBOARD_JSON" | jq '.dashboard' > "$FILENAME"
    COUNT=$((COUNT + 1))
done

# Cleanup
[ ! -z "$PF_PID" ] && kill $PF_PID

echo ""
echo -e "${GREEN}Backup complete!${NC}"
echo "Exported $COUNT dashboards to: $BACKUP_DIR"
echo ""
echo "To restore a dashboard:"
echo "  1. Login to Grafana"
echo "  2. Click '+' -> Import"
echo "  3. Upload JSON file from backup directory"
