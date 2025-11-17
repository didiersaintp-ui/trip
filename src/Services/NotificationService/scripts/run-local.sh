#!/bin/bash

# Script pour démarrer le NotificationService en local

set -e

echo "=== Starting NotificationService locally ==="

# Vérifier si PostgreSQL et Redis sont en cours d'exécution
if ! docker ps | grep -q postgres; then
    echo "Starting PostgreSQL with Docker..."
    docker run -d \
        --name notification-postgres \
        -e POSTGRES_DB=maas_notifications \
        -e POSTGRES_USER=postgres \
        -e POSTGRES_PASSWORD=postgres \
        -p 5432:5432 \
        postgres:16-alpine
fi

if ! docker ps | grep -q redis; then
    echo "Starting Redis with Docker..."
    docker run -d \
        --name notification-redis \
        -p 6379:6379 \
        redis:7-alpine
fi

# Attendre que les services soient prêts
echo "Waiting for PostgreSQL to be ready..."
sleep 5

# Appliquer les migrations
echo "Applying database migrations..."
cd "$(dirname "$0")/../NotificationService.Infrastructure"
dotnet ef database update --startup-project ../NotificationService.API

# Démarrer l'API
echo "Starting NotificationService API..."
cd ../NotificationService.API
dotnet run

echo "=== NotificationService is running on http://localhost:5005 ==="
