#!/bin/bash
set -e

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<-EOSQL
    -- Create databases
    CREATE DATABASE maas_users;
    CREATE DATABASE maas_fleet;
    CREATE DATABASE maas_routing;
    CREATE DATABASE maas_booking;
    CREATE DATABASE maas_payment;
    CREATE DATABASE maas_notification;
    CREATE DATABASE maas_analytics;
    CREATE DATABASE maas_integration;

    -- Grant privileges
    GRANT ALL PRIVILEGES ON DATABASE maas_users TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_fleet TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_routing TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_booking TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_payment TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_notification TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_analytics TO $POSTGRES_USER;
    GRANT ALL PRIVILEGES ON DATABASE maas_integration TO $POSTGRES_USER;
EOSQL

# Enable PostGIS extension for each database
for db in maas_users maas_fleet maas_routing maas_booking maas_payment maas_notification maas_analytics maas_integration; do
    psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$db" <<-EOSQL
        CREATE EXTENSION IF NOT EXISTS postgis;
        CREATE EXTENSION IF NOT EXISTS postgis_topology;
        CREATE EXTENSION IF NOT EXISTS pg_trgm;
        CREATE EXTENSION IF NOT EXISTS btree_gist;
        CREATE EXTENSION IF NOT EXISTS uuid-ossp;
EOSQL
done

echo "All databases created and configured successfully!"
