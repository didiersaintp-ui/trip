#!/bin/bash

###############################################################################
# MaaS Platform - Local Development Setup
# Sets up complete local development environment with Docker Compose
###############################################################################

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Directories
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
INFRA_DIR="$(dirname "$SCRIPT_DIR")"
PROJECT_ROOT="$(dirname "$INFRA_DIR")"
DOCKER_DIR="$INFRA_DIR/docker"

echo -e "${BLUE}========================================${NC}"
echo -e "${BLUE}MaaS Platform - Local Setup${NC}"
echo -e "${BLUE}========================================${NC}"

# Check prerequisites
echo -e "\n${YELLOW}Checking prerequisites...${NC}"

command -v docker >/dev/null 2>&1 || { echo -e "${RED}Docker is not installed${NC}"; exit 1; }
command -v docker-compose >/dev/null 2>&1 || { echo -e "${RED}Docker Compose is not installed${NC}"; exit 1; }
command -v dotnet >/dev/null 2>&1 || { echo -e "${RED}.NET SDK is not installed${NC}"; exit 1; }

echo -e "${GREEN}All prerequisites are installed${NC}"

# Create .env file if it doesn't exist
if [ ! -f "$DOCKER_DIR/.env" ]; then
    echo -e "\n${YELLOW}Creating .env file...${NC}"
    cat > "$DOCKER_DIR/.env" << 'EOF'
# PostgreSQL
POSTGRES_PASSWORD=maas_local_password_2024

# Redis
REDIS_PASSWORD=redis_local_password_2024

# RabbitMQ
RABBITMQ_PASSWORD=rabbitmq_local_password_2024

# JWT
JWT_SECRET=local-jwt-secret-minimum-32-characters-long-for-development

# Grafana
GRAFANA_PASSWORD=admin

# pgAdmin
PGADMIN_PASSWORD=admin

# Nominatim
NOMINATIM_PASSWORD=nominatim_local_password_2024

# Stripe (Test keys)
STRIPE_SECRET_KEY=sk_test_YOUR_TEST_KEY
STRIPE_PUBLISHABLE_KEY=pk_test_YOUR_TEST_KEY
STRIPE_WEBHOOK_SECRET=whsec_YOUR_WEBHOOK_SECRET

# Email (for notifications)
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_USER=your-email@gmail.com
SMTP_PASSWORD=your-app-password
EMAIL_FROM=noreply@maas-platform.local

# SMS (Twilio)
SMS_PROVIDER=twilio
TWILIO_ACCOUNT_SID=YOUR_ACCOUNT_SID
TWILIO_AUTH_TOKEN=YOUR_AUTH_TOKEN
TWILIO_FROM_NUMBER=+1234567890

# FCM (Push notifications)
FCM_SERVER_KEY=YOUR_FCM_SERVER_KEY
EOF
    echo -e "${GREEN}.env file created${NC}"
    echo -e "${YELLOW}Please update .env with your actual credentials${NC}"
else
    echo -e "${GREEN}.env file already exists${NC}"
fi

# Build .NET services
echo -e "\n${YELLOW}Building .NET services...${NC}"
cd "$PROJECT_ROOT/src"
dotnet build MaaS.sln
echo -e "${GREEN}.NET services built successfully${NC}"

# Start Docker Compose
echo -e "\n${YELLOW}Starting Docker Compose...${NC}"
cd "$DOCKER_DIR"

# Start infrastructure first
echo -e "${BLUE}Starting infrastructure services...${NC}"
docker-compose up -d postgres redis rabbitmq

# Wait for databases to be ready
echo -e "${YELLOW}Waiting for databases to be ready...${NC}"
sleep 10

# Run database migrations
echo -e "${BLUE}Running database migrations...${NC}"
cd "$PROJECT_ROOT"
bash "$SCRIPT_DIR/migrate-databases.sh" local

# Start remaining services
echo -e "\n${BLUE}Starting all services...${NC}"
cd "$DOCKER_DIR"
docker-compose up -d

# Wait for services to be healthy
echo -e "\n${YELLOW}Waiting for services to be healthy...${NC}"
sleep 30

# Display service URLs
echo -e "\n${GREEN}========================================${NC}"
echo -e "${GREEN}MaaS Platform is running!${NC}"
echo -e "${GREEN}========================================${NC}"
echo -e "\n${BLUE}Service URLs:${NC}"
echo -e "  ${YELLOW}User Service:${NC}        http://localhost:5001"
echo -e "  ${YELLOW}Fleet Service:${NC}       http://localhost:5002"
echo -e "  ${YELLOW}Routing Service:${NC}     http://localhost:5003"
echo -e "  ${YELLOW}Booking Service:${NC}     http://localhost:5004"
echo -e "  ${YELLOW}Payment Service:${NC}     http://localhost:5005"
echo -e "  ${YELLOW}Notification Service:${NC} http://localhost:5006"
echo -e "  ${YELLOW}Analytics Service:${NC}   http://localhost:5007"
echo -e "  ${YELLOW}Integration Service:${NC} http://localhost:5008"
echo -e "\n${BLUE}Admin Tools:${NC}"
echo -e "  ${YELLOW}pgAdmin:${NC}             http://localhost:5050 (admin@maas-platform.com / admin)"
echo -e "  ${YELLOW}Redis Commander:${NC}     http://localhost:8082"
echo -e "  ${YELLOW}RabbitMQ Management:${NC} http://localhost:15672 (maas_admin / rabbitmq_local_password_2024)"
echo -e "  ${YELLOW}Grafana:${NC}             http://localhost:3000 (admin / admin)"
echo -e "  ${YELLOW}Prometheus:${NC}          http://localhost:9090"
echo -e "  ${YELLOW}Jaeger:${NC}              http://localhost:16686"
echo -e "\n${BLUE}Routing Engines:${NC}"
echo -e "  ${YELLOW}OpenTripPlanner:${NC}     http://localhost:8080"
echo -e "  ${YELLOW}OSRM:${NC}                http://localhost:5000"
echo -e "  ${YELLOW}Nominatim:${NC}           http://localhost:8081"
echo -e "\n${YELLOW}Useful commands:${NC}"
echo -e "  ${GREEN}docker-compose logs -f [service]${NC}  View logs"
echo -e "  ${GREEN}docker-compose ps${NC}                 List services"
echo -e "  ${GREEN}docker-compose stop${NC}               Stop all services"
echo -e "  ${GREEN}docker-compose down${NC}               Stop and remove containers"
echo -e "  ${GREEN}docker-compose down -v${NC}            Stop and remove volumes"
echo -e "\n${GREEN}Setup complete!${NC}\n"
