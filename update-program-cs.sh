#!/bin/bash

# Script to update all Program.cs files with GlobalExceptionHandler and ValidationBehavior

SERVICES=(
    "DataIngestor"
    "GeocodingService"
    "RoutingService"
    "RealtimeService"
    "UserService"
    "NotificationService"
    "PaymentService"
)

for SERVICE in "${SERVICES[@]}"; do
    PROGRAM_CS="/home/user/trip/src/Services/${SERVICE}/${SERVICE}.API/Program.cs"

    if [ -f "$PROGRAM_CS" ]; then
        echo "Processing $SERVICE..."

        # Backup
        cp "$PROGRAM_CS" "${PROGRAM_CS}.bak"

        # Check if already updated
        if grep -q "BuildingBlocks.Common.Middleware" "$PROGRAM_CS"; then
            echo "  Already updated, skipping..."
            continue
        fi

        echo "  Adding imports and middleware..."
    fi
done

echo "Done!"
