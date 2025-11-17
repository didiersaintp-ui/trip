#!/bin/bash

# RealtimeService API Examples
# Make sure the service is running before executing these commands

BASE_URL="http://localhost:5050"

echo "=== RealtimeService API Examples ==="
echo ""

# Health Check
echo "1. Health Check"
curl -X GET "${BASE_URL}/health"
echo -e "\n"

# Get all trip updates
echo "2. Get all trip updates"
curl -X GET "${BASE_URL}/api/realtime/trip-updates"
echo -e "\n"

# Get trip updates for a specific route
echo "3. Get trip updates for route 123"
curl -X GET "${BASE_URL}/api/realtime/trip-updates?routeId=123"
echo -e "\n"

# Get trip updates for a specific route and direction
echo "4. Get trip updates for route 123, direction 0"
curl -X GET "${BASE_URL}/api/realtime/trip-updates?routeId=123&directionId=0"
echo -e "\n"

# Get specific trip update
echo "5. Get specific trip update"
curl -X GET "${BASE_URL}/api/realtime/trip-updates/trip_123"
echo -e "\n"

# Get all vehicle positions
echo "6. Get all vehicle positions"
curl -X GET "${BASE_URL}/api/realtime/vehicle-positions"
echo -e "\n"

# Get vehicle positions for a specific route
echo "7. Get vehicle positions for route 123"
curl -X GET "${BASE_URL}/api/realtime/vehicle-positions?routeId=123"
echo -e "\n"

# Get vehicle positions in a bounding box (Paris area example)
echo "8. Get vehicle positions in bounding box"
curl -X GET "${BASE_URL}/api/realtime/vehicle-positions?minLat=48.8&minLon=2.2&maxLat=48.9&maxLon=2.4"
echo -e "\n"

# Get specific vehicle position
echo "9. Get specific vehicle position"
curl -X GET "${BASE_URL}/api/realtime/vehicle-positions/vehicle_456"
echo -e "\n"

# Get all active alerts
echo "10. Get all active alerts"
curl -X GET "${BASE_URL}/api/realtime/alerts"
echo -e "\n"

# Get alerts for a specific route
echo "11. Get alerts for route 123"
curl -X GET "${BASE_URL}/api/realtime/alerts?routeId=123"
echo -e "\n"

# Get alerts for a specific stop
echo "12. Get alerts for stop 789"
curl -X GET "${BASE_URL}/api/realtime/alerts?stopId=789"
echo -e "\n"

# Get severe alerts only
echo "13. Get severe alerts only"
curl -X GET "${BASE_URL}/api/realtime/alerts?severity=SEVERE"
echo -e "\n"

# Get specific alert
echo "14. Get specific alert"
curl -X GET "${BASE_URL}/api/realtime/alerts/alert_001"
echo -e "\n"

echo "=== Examples completed ==="
