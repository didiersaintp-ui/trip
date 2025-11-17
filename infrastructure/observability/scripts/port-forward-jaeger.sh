#!/bin/bash
# Port-forward Jaeger for local access

NAMESPACE="monitoring"
SERVICE="jaeger-query"
LOCAL_PORT="16686"
REMOTE_PORT="16686"

echo "Starting port-forward for Jaeger..."
echo "URL: http://localhost:$LOCAL_PORT"
echo ""
echo "Press Ctrl+C to stop"
echo ""

kubectl port-forward -n $NAMESPACE svc/$SERVICE $LOCAL_PORT:$REMOTE_PORT
