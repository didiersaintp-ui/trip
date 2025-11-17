#!/bin/bash

################################################################################
# OSM Import Script for PostGIS
# Complete automated import of OpenStreetMap France data
################################################################################

set -e  # Exit on error
set -u  # Exit on undefined variable

# Configuration
DATA_DIR="${OSM_DATA_DIR:-/var/lib/osm}"
DB_HOST="${POSTGRES_HOST:-localhost}"
DB_PORT="${POSTGRES_PORT:-5432}"
DB_NAME="${POSTGRES_DB:-geocoding_db}"
DB_USER="${POSTGRES_USER:-postgres}"
DB_PASSWORD="${POSTGRES_PASSWORD:-}"

CACHE_SIZE="${OSM_CACHE_SIZE:-4000}"  # MB
NUM_PROCESSES="${OSM_NUM_PROCESSES:-4}"

FRANCE_URL="https://download.geofabrik.de/europe/france-latest.osm.pbf"
FRANCE_MD5_URL="${FRANCE_URL}.md5"

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Logging functions
log_info() {
    echo -e "${GREEN}[INFO]${NC} $(date '+%Y-%m-%d %H:%M:%S') - $1"
}

log_warn() {
    echo -e "${YELLOW}[WARN]${NC} $(date '+%Y-%m-%d %H:%M:%S') - $1"
}

log_error() {
    echo -e "${RED}[ERROR]${NC} $(date '+%Y-%m-%d %H:%M:%S') - $1" >&2
}

# Check prerequisites
check_prerequisites() {
    log_info "Checking prerequisites..."

    local missing_tools=()

    command -v osm2pgsql >/dev/null 2>&1 || missing_tools+=("osm2pgsql")
    command -v psql >/dev/null 2>&1 || missing_tools+=("postgresql-client")
    command -v wget >/dev/null 2>&1 || missing_tools+=("wget")
    command -v md5sum >/dev/null 2>&1 || missing_tools+=("md5sum")

    if [ ${#missing_tools[@]} -gt 0 ]; then
        log_error "Missing required tools: ${missing_tools[*]}"
        log_error "Install them with: apt-get install osm2pgsql postgresql-client wget coreutils"
        exit 1
    fi

    log_info "All prerequisites satisfied"
}

# Create data directory
setup_data_directory() {
    log_info "Setting up data directory: ${DATA_DIR}"

    mkdir -p "${DATA_DIR}"
    cd "${DATA_DIR}"

    log_info "Data directory ready"
}

# Download OSM data
download_osm_data() {
    local pbf_file="${DATA_DIR}/france-latest.osm.pbf"
    local md5_file="${DATA_DIR}/france-latest.osm.pbf.md5"

    log_info "Downloading OSM France data..."
    log_info "URL: ${FRANCE_URL}"
    log_info "This may take a while (file is ~3.5 GB)..."

    # Download with progress bar
    wget --continue --show-progress --progress=bar:force \
        -O "${pbf_file}" "${FRANCE_URL}" 2>&1 | \
        sed -u 's/.* \([0-9]\+%\)\ \+\([0-9.]\+.\) \(.*\)/\1 Downloaded: \2 Speed: \3/' | \
        while read line; do
            log_info "${line}"
        done

    # Download MD5 checksum
    log_info "Downloading MD5 checksum..."
    wget -q -O "${md5_file}" "${FRANCE_MD5_URL}"

    log_info "Download completed"
}

# Verify checksum
verify_checksum() {
    local pbf_file="${DATA_DIR}/france-latest.osm.pbf"
    local md5_file="${DATA_DIR}/france-latest.osm.pbf.md5"

    log_info "Verifying MD5 checksum..."

    if [ ! -f "${md5_file}" ]; then
        log_warn "MD5 file not found, skipping verification"
        return 0
    fi

    local expected_md5=$(cut -d' ' -f1 "${md5_file}")
    local actual_md5=$(md5sum "${pbf_file}" | cut -d' ' -f1)

    log_info "Expected MD5: ${expected_md5}"
    log_info "Actual MD5:   ${actual_md5}"

    if [ "${expected_md5}" != "${actual_md5}" ]; then
        log_error "MD5 checksum mismatch! File may be corrupted."
        exit 1
    fi

    log_info "Checksum verification successful"
}

# Create style file
create_style_file() {
    local style_file="${DATA_DIR}/geocoding.style"

    log_info "Creating optimized style file..."

    cat > "${style_file}" << 'EOF'
# OSM2PGSQL Style for Geocoding
# Optimized for address and place search

node,way   name          text         linear
node,way   place         text         polygon
node,way   amenity       text         polygon
node,way   shop          text         polygon
node,way   tourism       text         polygon
node,way   leisure       text         polygon
node,way   landuse       text         polygon
node,way   highway       text         linear
node,way   railway       text         linear
node,way   waterway      text         linear
node,way   addr:housenumber  text    linear
node,way   addr:street   text         linear
node,way   addr:city     text         linear
node,way   addr:postcode text         linear
node,way   addr:country  text         linear
node,way   addr:full     text         linear
node,way   boundary      text         polygon
node,way   admin_level   text         polygon
node,way   postal_code   text         polygon
node,way   is_in         text         linear
node,way   population    text         linear
EOF

    log_info "Style file created: ${style_file}"
}

# Initialize database
init_database() {
    log_info "Initializing PostGIS database..."

    export PGPASSWORD="${DB_PASSWORD}"

    # Check if PostGIS extension exists
    local has_postgis=$(psql -h "${DB_HOST}" -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" \
        -tAc "SELECT COUNT(*) FROM pg_extension WHERE extname='postgis'")

    if [ "${has_postgis}" -eq 0 ]; then
        log_info "Creating PostGIS extension..."
        psql -h "${DB_HOST}" -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" \
            -c "CREATE EXTENSION IF NOT EXISTS postgis;"
        psql -h "${DB_HOST}" -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" \
            -c "CREATE EXTENSION IF NOT EXISTS hstore;"
    else
        log_info "PostGIS extension already exists"
    fi

    log_info "Database initialized"
}

# Import OSM data
import_osm_data() {
    local pbf_file="${DATA_DIR}/france-latest.osm.pbf"
    local style_file="${DATA_DIR}/geocoding.style"

    log_info "Starting OSM data import with osm2pgsql..."
    log_info "Cache size: ${CACHE_SIZE} MB"
    log_info "Number of processes: ${NUM_PROCESSES}"
    log_info "This will take several hours..."

    export PGPASSWORD="${DB_PASSWORD}"

    osm2pgsql \
        --create \
        --database "${DB_NAME}" \
        --host "${DB_HOST}" \
        --port "${DB_PORT}" \
        --username "${DB_USER}" \
        --slim \
        --cache "${CACHE_SIZE}" \
        --number-processes "${NUM_PROCESSES}" \
        --hstore \
        --multi-geometry \
        --style "${style_file}" \
        --prefix planet_osm \
        --latlong \
        --verbose \
        "${pbf_file}"

    log_info "OSM data import completed"
}

# Create spatial indexes
create_indexes() {
    log_info "Creating spatial indexes..."

    export PGPASSWORD="${DB_PASSWORD}"

    psql -h "${DB_HOST}" -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" << 'EOF'
-- Spatial indexes
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_way ON planet_osm_point USING GIST(way);
CREATE INDEX IF NOT EXISTS idx_planet_osm_line_way ON planet_osm_line USING GIST(way);
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_way ON planet_osm_polygon USING GIST(way);
CREATE INDEX IF NOT EXISTS idx_planet_osm_roads_way ON planet_osm_roads USING GIST(way);

-- Name indexes
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_name ON planet_osm_point(name) WHERE name IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_line_name ON planet_osm_line(name) WHERE name IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_name ON planet_osm_polygon(name) WHERE name IS NOT NULL;

-- Address indexes
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_addr_street ON planet_osm_point("addr:street") WHERE "addr:street" IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_addr_housenumber ON planet_osm_point("addr:housenumber") WHERE "addr:housenumber" IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_addr_street ON planet_osm_polygon("addr:street") WHERE "addr:street" IS NOT NULL;

-- Category indexes
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_amenity ON planet_osm_point(amenity) WHERE amenity IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_shop ON planet_osm_point(shop) WHERE shop IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_tourism ON planet_osm_point(tourism) WHERE tourism IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_amenity ON planet_osm_polygon(amenity) WHERE amenity IS NOT NULL;

-- Place indexes
CREATE INDEX IF NOT EXISTS idx_planet_osm_point_place ON planet_osm_point(place) WHERE place IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_place ON planet_osm_polygon(place) WHERE place IS NOT NULL;

-- Boundary indexes
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_boundary ON planet_osm_polygon(boundary) WHERE boundary IS NOT NULL;
CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_admin_level ON planet_osm_polygon(admin_level) WHERE admin_level IS NOT NULL;
EOF

    log_info "Indexes created successfully"
}

# Optimize database
optimize_database() {
    log_info "Optimizing database with VACUUM ANALYZE..."

    export PGPASSWORD="${DB_PASSWORD}"

    psql -h "${DB_HOST}" -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" << 'EOF'
VACUUM ANALYZE planet_osm_point;
VACUUM ANALYZE planet_osm_line;
VACUUM ANALYZE planet_osm_polygon;
VACUUM ANALYZE planet_osm_roads;
EOF

    log_info "Database optimization completed"
}

# Show statistics
show_statistics() {
    log_info "Gathering database statistics..."

    export PGPASSWORD="${DB_PASSWORD}"

    psql -h "${DB_HOST}" -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" << 'EOF'
\echo '=== OSM Import Statistics ==='
\echo ''
\echo 'Table sizes:'
SELECT
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size,
    n_live_tup AS rows
FROM pg_stat_user_tables
WHERE tablename LIKE 'planet_osm%'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC;

\echo ''
\echo 'Total database size:'
SELECT pg_size_pretty(pg_database_size(current_database())) AS database_size;

\echo ''
\echo 'Points with names:'
SELECT COUNT(*) FROM planet_osm_point WHERE name IS NOT NULL;

\echo 'Places:'
SELECT COUNT(*) FROM planet_osm_point WHERE place IS NOT NULL;

\echo 'Amenities:'
SELECT COUNT(*) FROM planet_osm_point WHERE amenity IS NOT NULL;
EOF
}

# Cleanup
cleanup() {
    log_info "Cleaning up temporary files..."
    # Keep the PBF file for potential updates
    rm -f "${DATA_DIR}"/*.md5
    log_info "Cleanup completed"
}

# Main execution
main() {
    log_info "Starting OSM France import process"
    log_info "============================================"

    check_prerequisites
    setup_data_directory

    # Check if PBF file already exists
    if [ -f "${DATA_DIR}/france-latest.osm.pbf" ]; then
        log_warn "OSM file already exists, skipping download"
        log_info "Delete it manually to force re-download"
    else
        download_osm_data
        verify_checksum
    fi

    create_style_file
    init_database
    import_osm_data
    create_indexes
    optimize_database
    show_statistics
    cleanup

    log_info "============================================"
    log_info "OSM France import completed successfully!"
    log_info "Database: ${DB_NAME} on ${DB_HOST}:${DB_PORT}"
}

# Run main function
main "$@"
