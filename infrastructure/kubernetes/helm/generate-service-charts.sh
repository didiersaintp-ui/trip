#!/bin/bash
set -e

# Script to generate Helm charts for all microservices from user-service template

SERVICES=(
  "fleet-service:maas_fleet:Fleet Service (Vehicle Management, Operators, Real-time Tracking):fleet:vehicles"
  "routing-service:maas_routing:Routing Service (Route Planning, Multimodal Itineraries, GTFS Integration):routing:trip-planning"
  "booking-service:maas_booking:Booking Service (Reservations, Trip Management):booking:reservations"
  "payment-service:maas_payment:Payment Service (Transactions, Billing, Invoices):payment:billing"
  "notification-service:maas_notification:Notification Service (Email, SMS, Push Notifications):notification:messaging"
  "analytics-service:maas_analytics:Analytics Service (Data Processing, Reporting, BI):analytics:reporting"
  "integration-service:maas_integration:Integration Service (External APIs, GTFS, MDS):integration:apis"
)

CHART_DIR="/home/user/trip/infrastructure/kubernetes/helm/charts"

for service_config in "${SERVICES[@]}"; do
  IFS=':' read -r service_name db_name description keyword1 keyword2 <<< "$service_config"

  echo "Generating chart for $service_name..."

  # Update Chart.yaml
  cat > "$CHART_DIR/$service_name/Chart.yaml" << EOF
apiVersion: v2
name: $service_name
description: MaaS Platform - $description
type: application
version: 1.0.0
appVersion: "1.0.0"
keywords:
  - maas
  - mobility
  - $keyword1
  - $keyword2
home: https://github.com/your-org/maas-platform
maintainers:
  - name: MaaS Platform Team
    email: team@maas-platform.com
EOF

  # Update values.yaml - database name
  sed -i "s/name: maas_users/name: $db_name/g" "$CHART_DIR/$service_name/values.yaml"
  sed -i "s|repository: maas-platform/user-service|repository: maas-platform/$service_name|g" "$CHART_DIR/$service_name/values.yaml"
  sed -i "s|path: /api/v1/users|path: /api/v1/${service_name%-service}|g" "$CHART_DIR/$service_name/values.yaml"
  sed -i "s/user-service/$service_name/g" "$CHART_DIR/$service_name/values.yaml"

  # Update _helpers.tpl
  sed -i "s/user-service/$service_name/g" "$CHART_DIR/$service_name/templates/_helpers.tpl"

  echo "Chart for $service_name generated successfully!"
done

echo "All service charts generated!"
