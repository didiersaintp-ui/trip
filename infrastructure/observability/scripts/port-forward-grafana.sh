#!/bin/bash
# Port-forward Grafana for local access

NAMESPACE="monitoring"
SERVICE="grafana"
LOCAL_PORT="3000"
REMOTE_PORT="3000"

echo "Starting port-forward for Grafana..."
echo "URL: http://localhost:$LOCAL_PORT"
echo "Default credentials: admin / changeme123!"
echo ""
echo "Press Ctrl+C to stop"
echo ""

kubectl port-forward -n $NAMESPACE svc/$SERVICE $LOCAL_PORT:$REMOTE_PORT
