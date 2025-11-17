#!/bin/bash

# Run all tests script
# This script runs all test suites and generates coverage reports

set -e

echo "========================================="
echo "Running MaaS Platform Test Suite"
echo "========================================="

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Directories
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
TESTS_DIR="$ROOT_DIR/tests"
COVERAGE_DIR="$ROOT_DIR/coverage"
RESULTS_DIR="$ROOT_DIR/test-results"

# Clean previous results
echo "Cleaning previous test results..."
rm -rf "$COVERAGE_DIR" "$RESULTS_DIR"
mkdir -p "$COVERAGE_DIR" "$RESULTS_DIR"

# Function to run .NET tests
run_dotnet_tests() {
    local test_type=$1
    local test_path=$2

    echo ""
    echo "${YELLOW}=========================================${NC}"
    echo "${YELLOW}Running $test_type${NC}"
    echo "${YELLOW}=========================================${NC}"

    dotnet test "$test_path" \
        --configuration Release \
        --logger "trx;LogFileName=$test_type-results.trx" \
        --logger "console;verbosity=detailed" \
        --collect:"XPlat Code Coverage" \
        --results-directory "$COVERAGE_DIR/$test_type" \
        --settings "$ROOT_DIR/coverlet.runsettings" \
        -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=opencover

    if [ $? -eq 0 ]; then
        echo "${GREEN}✓ $test_type passed${NC}"
    else
        echo "${RED}✗ $test_type failed${NC}"
        exit 1
    fi
}

# 1. Unit Tests
echo ""
echo "${GREEN}Step 1: Running Unit Tests${NC}"
echo "----------------------------------------"

for service in UserService BookingService RoutingService GeocodingService RealtimeService; do
    if [ -d "$TESTS_DIR/UnitTests/${service}.UnitTests" ]; then
        run_dotnet_tests "${service}-UnitTests" "$TESTS_DIR/UnitTests/${service}.UnitTests"
    fi
done

run_dotnet_tests "DataImport-UnitTests" "$TESTS_DIR/UnitTests/DataImport.UnitTests"

# 2. Integration Tests
echo ""
echo "${GREEN}Step 2: Running Integration Tests${NC}"
echo "----------------------------------------"

# Start required services with Docker Compose
echo "Starting test infrastructure..."
docker-compose -f "$ROOT_DIR/docker-compose.test.yml" up -d

# Wait for services to be ready
echo "Waiting for services to be ready..."
sleep 30

for service in BookingService UserService RoutingService; do
    if [ -d "$TESTS_DIR/IntegrationTests/${service}.IntegrationTests" ]; then
        run_dotnet_tests "${service}-IntegrationTests" "$TESTS_DIR/IntegrationTests/${service}.IntegrationTests"
    fi
done

# Stop test infrastructure
docker-compose -f "$ROOT_DIR/docker-compose.test.yml" down

# 3. Performance Tests (optional, skip on CI)
if [ -z "$CI" ]; then
    echo ""
    echo "${GREEN}Step 3: Running Performance Tests${NC}"
    echo "----------------------------------------"

    dotnet run --project "$TESTS_DIR/PerformanceTests" \
        --configuration Release \
        -- --filter '*' --exporters json html

    if [ $? -eq 0 ]; then
        echo "${GREEN}✓ Performance tests completed${NC}"
    else
        echo "${YELLOW}⚠ Performance tests failed (non-critical)${NC}"
    fi
fi

# 4. E2E Tests
echo ""
echo "${GREEN}Step 4: Running E2E Tests${NC}"
echo "----------------------------------------"

# Start full application stack
echo "Starting application stack..."
docker-compose up -d

# Wait for application to be ready
echo "Waiting for application to be ready..."
timeout 120 bash -c 'until curl -f http://localhost:3000/health; do sleep 5; done' || {
    echo "${RED}✗ Application failed to start${NC}"
    docker-compose logs
    exit 1
}

# Run Playwright tests
cd "$TESTS_DIR/E2ETests"
npm ci
npx playwright install --with-deps
npm test

if [ $? -eq 0 ]; then
    echo "${GREEN}✓ E2E tests passed${NC}"
else
    echo "${RED}✗ E2E tests failed${NC}"
    exit 1
fi

cd "$ROOT_DIR"

# Stop application stack
docker-compose down

# 5. Generate Coverage Report
echo ""
echo "${GREEN}Step 5: Generating Coverage Report${NC}"
echo "----------------------------------------"

# Install ReportGenerator if not already installed
dotnet tool install -g dotnet-reportgenerator-globaltool || true

# Generate combined coverage report
reportgenerator \
    -reports:"$COVERAGE_DIR/**/coverage.opencover.xml" \
    -targetdir:"$COVERAGE_DIR/report" \
    -reporttypes:"Html;JsonSummary;Badges;TextSummary" \
    -historydir:"$COVERAGE_DIR/history"

# Display coverage summary
echo ""
echo "${YELLOW}=========================================${NC}"
echo "${YELLOW}Coverage Summary${NC}"
echo "${YELLOW}=========================================${NC}"
cat "$COVERAGE_DIR/report/Summary.txt"

# Check coverage threshold
COVERAGE=$(jq -r '.summary.linecoverage' "$COVERAGE_DIR/report/Summary.json")
THRESHOLD=80

echo ""
if (( $(echo "$COVERAGE >= $THRESHOLD" | bc -l) )); then
    echo "${GREEN}✓ Code coverage: ${COVERAGE}% (threshold: ${THRESHOLD}%)${NC}"
else
    echo "${RED}✗ Code coverage: ${COVERAGE}% is below threshold: ${THRESHOLD}%${NC}"
    exit 1
fi

# 6. Summary
echo ""
echo "${GREEN}=========================================${NC}"
echo "${GREEN}All Tests Passed Successfully!${NC}"
echo "${GREEN}=========================================${NC}"
echo ""
echo "Test results: $RESULTS_DIR"
echo "Coverage report: $COVERAGE_DIR/report/index.html"
echo ""
echo "Open coverage report with:"
echo "  ${YELLOW}open $COVERAGE_DIR/report/index.html${NC}"
echo ""
