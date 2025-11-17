#!/bin/bash
# Port-forward Prometheus for local access

NAMESPACE="monitoring"
SERVICE="prometheus"
LOCAL_PORT="9090"
REMOTE_PORT="9090"

echo "Starting port-forward for Prometheus..."
echo "URL: http://localhost:$LOCAL_PORT"
echo ""
echo "Press Ctrl+C to stop"
echo ""

kubectl port-forward -n $NAMESPACE svc/$SERVICE $LOCAL_PORT:$REMOTE_PORT
