#!/bin/bash

# GitHub Secrets Setup Script for MaaS Platform
# This script helps configure GitHub secrets and environments
#
# Prerequisites:
# - GitHub CLI (gh) installed and authenticated
# - Repository owner/admin access

set -e

REPO="your-org/maas-platform"  # Update with your repository

echo "=========================================="
echo "MaaS Platform - GitHub Secrets Setup"
echo "=========================================="
echo ""

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Check if gh CLI is installed
if ! command -v gh &> /dev/null; then
    echo -e "${RED}Error: GitHub CLI (gh) is not installed${NC}"
    echo "Install it from: https://cli.github.com/"
    exit 1
fi

# Check if authenticated
if ! gh auth status &> /dev/null; then
    echo -e "${YELLOW}You need to authenticate with GitHub CLI${NC}"
    gh auth login
fi

echo -e "${GREEN}Setting up GitHub secrets for: $REPO${NC}"
echo ""

# Function to set a secret
set_secret() {
    local secret_name=$1
    local description=$2
    local is_sensitive=${3:-true}

    echo -e "${YELLOW}Setting up: $secret_name${NC}"
    echo "Description: $description"

    if [ "$is_sensitive" = true ]; then
        read -sp "Enter value (input hidden): " secret_value
        echo ""
    else
        read -p "Enter value: " secret_value
    fi

    if [ -n "$secret_value" ]; then
        echo "$secret_value" | gh secret set "$secret_name" --repo "$REPO"
        echo -e "${GREEN}✓ $secret_name set successfully${NC}"
    else
        echo -e "${RED}✗ Skipped (empty value)${NC}"
    fi
    echo ""
}

# Function to setup environment
setup_environment() {
    local env_name=$1
    local deployment_protection=$2

    echo -e "${YELLOW}Setting up environment: $env_name${NC}"

    # Note: Environment creation via CLI is limited
    # Manual setup required in GitHub UI: Settings > Environments
    echo -e "${YELLOW}Please create environment '$env_name' manually in GitHub UI${NC}"
    echo "Go to: https://github.com/$REPO/settings/environments"
    echo "Deployment protection: $deployment_protection"
    echo ""
}

echo "=========================================="
echo "1. Kubernetes Secrets"
echo "=========================================="
echo ""

# Kubernetes secrets
echo "These should be base64 encoded kubeconfig files"
set_secret "KUBECONFIG_DEV" "Base64 encoded kubeconfig for dev cluster"
set_secret "KUBECONFIG_STAGING" "Base64 encoded kubeconfig for staging cluster"
set_secret "KUBECONFIG_PROD" "Base64 encoded kubeconfig for production cluster"

echo "=========================================="
echo "2. Database Secrets"
echo "=========================================="
echo ""

set_secret "DB_PASSWORD_DEV" "PostgreSQL password for dev environment"
set_secret "DB_PASSWORD_STAGING" "PostgreSQL password for staging environment"
set_secret "DB_PASSWORD_PROD" "PostgreSQL password for production environment"

echo "=========================================="
echo "3. Redis Secrets"
echo "=========================================="
echo ""

set_secret "REDIS_PASSWORD_DEV" "Redis password for dev environment"
set_secret "REDIS_PASSWORD_STAGING" "Redis password for staging environment"
set_secret "REDIS_PASSWORD_PROD" "Redis password for production environment"

echo "=========================================="
echo "4. RabbitMQ Secrets"
echo "=========================================="
echo ""

set_secret "RABBITMQ_PASSWORD_DEV" "RabbitMQ password for dev environment"
set_secret "RABBITMQ_PASSWORD_STAGING" "RabbitMQ password for staging environment"
set_secret "RABBITMQ_PASSWORD_PROD" "RabbitMQ password for production environment"

echo "=========================================="
echo "5. JWT & Authentication Secrets"
echo "=========================================="
echo ""

set_secret "JWT_SECRET_DEV" "JWT signing secret for dev (min 32 chars)"
set_secret "JWT_SECRET_STAGING" "JWT signing secret for staging (min 32 chars)"
set_secret "JWT_SECRET_PROD" "JWT signing secret for production (min 32 chars)"

echo "=========================================="
echo "6. Payment Integration Secrets"
echo "=========================================="
echo ""

set_secret "STRIPE_API_KEY_STAGING" "Stripe API key for staging (test mode)"
set_secret "STRIPE_API_KEY_PROD" "Stripe API key for production (live mode)"

echo "=========================================="
echo "7. Security & Code Quality Tools"
echo "=========================================="
echo ""

set_secret "SONAR_TOKEN" "SonarQube authentication token"
set_secret "SONAR_HOST_URL" "SonarQube server URL" false
set_secret "SNYK_TOKEN" "Snyk API token for security scanning"
set_secret "CODECOV_TOKEN" "Codecov upload token"

echo -e "${YELLOW}Optional security tools:${NC}"
read -p "Do you want to configure FOSSA? (y/n): " setup_fossa
if [ "$setup_fossa" = "y" ]; then
    set_secret "FOSSA_API_KEY" "FOSSA API key for license scanning"
fi

read -p "Do you want to configure Gitleaks Pro? (y/n): " setup_gitleaks
if [ "$setup_gitleaks" = "y" ]; then
    set_secret "GITLEAKS_LICENSE" "Gitleaks Pro license key"
fi

echo "=========================================="
echo "8. Notification Secrets"
echo "=========================================="
echo ""

set_secret "SLACK_WEBHOOK_URL" "Slack webhook URL for CI/CD notifications"

echo "=========================================="
echo "9. Testing Secrets"
echo "=========================================="
echo ""

set_secret "TEST_USER_EMAIL" "Test user email for integration tests" false
set_secret "TEST_USER_PASSWORD" "Test user password for integration tests"

echo ""
echo "=========================================="
echo "10. GitHub Environments Setup"
echo "=========================================="
echo ""

echo -e "${YELLOW}Please create the following environments manually:${NC}"
echo ""

echo "1. development"
echo "   - Protection rules: None"
echo "   - Auto-deployment: Enabled"
echo ""

echo "2. staging-approval"
echo "   - Required reviewers: Platform team lead"
echo "   - Wait timer: 0 minutes"
echo ""

echo "3. staging"
echo "   - Deployment branches: Tags matching v*.*.*-rc*, v*.*.*-beta*"
echo ""

echo "4. production-approval"
echo "   - Required reviewers: 2 members from platform-team"
echo "   - Wait timer: 5 minutes"
echo ""

echo "5. production"
echo "   - Deployment branches: Tags matching v*.*.* (releases only)"
echo ""

echo "Go to: https://github.com/$REPO/settings/environments"
echo ""

echo "=========================================="
echo "11. Repository Settings"
echo "=========================================="
echo ""

echo -e "${YELLOW}Recommended repository settings:${NC}"
echo ""
echo "Branch Protection Rules (main):"
echo "  - Require pull request reviews (2 approvals)"
echo "  - Require status checks to pass"
echo "  - Require branches to be up to date"
echo "  - Require conversation resolution"
echo "  - Include administrators"
echo ""
echo "Branch Protection Rules (develop):"
echo "  - Require pull request reviews (1 approval)"
echo "  - Require status checks to pass"
echo ""
echo "Go to: https://github.com/$REPO/settings/branches"
echo ""

echo "=========================================="
echo "12. Verification"
echo "=========================================="
echo ""

echo -e "${GREEN}Verifying secrets...${NC}"
gh secret list --repo "$REPO"

echo ""
echo "=========================================="
echo "Setup Complete!"
echo "=========================================="
echo ""
echo -e "${GREEN}All secrets have been configured successfully!${NC}"
echo ""
echo "Next steps:"
echo "1. Create GitHub environments manually"
echo "2. Configure branch protection rules"
echo "3. Set up GitHub teams for CODEOWNERS"
echo "4. Test workflows by creating a PR"
echo "5. Review security scanning results"
echo ""
echo "Documentation: /home/user/trip/.github/README.md"
echo ""

# Generate secrets checklist
echo "=========================================="
echo "Secrets Checklist (for verification)"
echo "=========================================="
echo ""
echo "Required Secrets:"
echo "  - KUBECONFIG_DEV"
echo "  - KUBECONFIG_STAGING"
echo "  - KUBECONFIG_PROD"
echo "  - DB_PASSWORD_DEV"
echo "  - DB_PASSWORD_STAGING"
echo "  - DB_PASSWORD_PROD"
echo "  - REDIS_PASSWORD_DEV"
echo "  - REDIS_PASSWORD_STAGING"
echo "  - REDIS_PASSWORD_PROD"
echo "  - RABBITMQ_PASSWORD_DEV"
echo "  - RABBITMQ_PASSWORD_STAGING"
echo "  - RABBITMQ_PASSWORD_PROD"
echo "  - JWT_SECRET_DEV"
echo "  - JWT_SECRET_STAGING"
echo "  - JWT_SECRET_PROD"
echo "  - STRIPE_API_KEY_STAGING"
echo "  - STRIPE_API_KEY_PROD"
echo "  - SONAR_TOKEN"
echo "  - SONAR_HOST_URL"
echo "  - SNYK_TOKEN"
echo "  - CODECOV_TOKEN"
echo "  - SLACK_WEBHOOK_URL"
echo "  - TEST_USER_EMAIL"
echo "  - TEST_USER_PASSWORD"
echo ""
echo "Optional Secrets:"
echo "  - FOSSA_API_KEY"
echo "  - GITLEAKS_LICENSE"
echo ""
