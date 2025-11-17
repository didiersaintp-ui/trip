#!/bin/bash

# Script pour initialiser la base de données du NotificationService

set -e

echo "=== NotificationService Database Initialization ==="

# Vérifier si dotnet ef est installé
if ! dotnet tool list -g | grep -q "dotnet-ef"; then
    echo "Installing dotnet-ef tool..."
    dotnet tool install --global dotnet-ef
fi

# Aller dans le dossier Infrastructure
cd "$(dirname "$0")/../NotificationService.Infrastructure"

echo "Creating initial migration..."
dotnet ef migrations add InitialCreate \
    --startup-project ../NotificationService.API \
    --output-dir Persistence/Migrations

echo "Applying migrations to database..."
dotnet ef database update \
    --startup-project ../NotificationService.API

echo "=== Database initialization complete ==="
