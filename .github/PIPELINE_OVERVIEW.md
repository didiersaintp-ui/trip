# MaaS Platform - CI/CD Pipeline Overview

## Architecture Globale

```
┌─────────────────────────────────────────────────────────────────┐
│                         Developer Workflow                       │
└─────────────────────────────────────────────────────────────────┘
                                 │
                                 ▼
┌─────────────────────────────────────────────────────────────────┐
│                          Source Control                          │
│                        (GitHub Repository)                       │
└─────────────────────────────────────────────────────────────────┘
                                 │
                    ┌────────────┼────────────┐
                    ▼            ▼            ▼
              ┌─────────┐  ┌─────────┐  ┌─────────┐
              │   PR    │  │  Push   │  │  Tag    │
              │ Trigger │  │ Trigger │  │ Trigger │
              └─────────┘  └─────────┘  └─────────┘
                    │            │            │
                    ▼            ▼            ▼
┌─────────────────────────────────────────────────────────────────┐
│                        CI/CD Pipelines                           │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │   Quality    │  │      CI      │  │   Security   │          │
│  │    Checks    │  │   Pipeline   │  │    Scans     │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │    Docker    │  │   Deploy     │  │   Deploy     │          │
│  │    Build     │  │     Dev      │  │   Staging    │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
│  ┌──────────────┐                                               │
│  │   Deploy     │                                               │
│  │  Production  │                                               │
│  └──────────────┘                                               │
└─────────────────────────────────────────────────────────────────┘
                                 │
                    ┌────────────┼────────────┐
                    ▼            ▼            ▼
              ┌─────────┐  ┌─────────┐  ┌─────────┐
              │   Dev   │  │ Staging │  │   Prod  │
              │  Cluster│  │ Cluster │  │ Cluster │
              └─────────┘  └─────────┘  └─────────┘
```

## Workflows Détaillés

### 1. Pull Request Flow

```
Developer creates PR
        │
        ▼
┌───────────────────┐
│  Quality Checks   │ ◄── Parallel execution
├───────────────────┤
│ • Code style      │
│ • Test coverage   │
│ • Security scan   │
│ • Documentation   │
│ • PR size check   │
└───────────────────┘
        │
        ▼
┌───────────────────┐
│   CI Pipeline     │
├───────────────────┤
│ • Build all       │
│ • Run tests       │
│ • Code coverage   │
│ • SonarQube       │
└───────────────────┘
        │
        ▼
    All checks pass?
        │
    ├── NO ──► Fix issues
    │
    └── YES
        │
        ▼
    Code review
        │
        ▼
    Merge to main
```

### 2. Continuous Integration Flow

```
Push to main/develop
        │
        ▼
┌───────────────────────────────────────┐
│         CI Pipeline (Parallel)         │
├───────────────────────────────────────┤
│                                        │
│  ┌──────────────┐  ┌──────────────┐  │
│  │ Code Quality │  │ Build Matrix │  │
│  │              │  │              │  │
│  │ • Formatting │  │ • 8 Services │  │
│  │ • Linting    │  │ • Unit tests │  │
│  └──────────────┘  └──────────────┘  │
│                                        │
│  ┌──────────────┐  ┌──────────────┐  │
│  │ Integration  │  │  Security    │  │
│  │    Tests     │  │   Scans      │  │
│  │              │  │              │  │
│  │ • E2E tests  │  │ • SAST       │  │
│  │ • DB tests   │  │ • Secrets    │  │
│  └──────────────┘  └──────────────┘  │
│                                        │
│  ┌──────────────┐                     │
│  │   Coverage   │                     │
│  │              │                     │
│  │ • Generate   │                     │
│  │ • Upload     │                     │
│  │ • Validate   │                     │
│  └──────────────┘                     │
└───────────────────────────────────────┘
        │
        ▼
   All passed?
        │
        └── YES ──► Trigger Docker Build
```

### 3. Docker Build & Push Flow

```
CI Pipeline Success
        │
        ▼
┌───────────────────────────────────────┐
│      Docker Build (Matrix: 8 svcs)    │
├───────────────────────────────────────┤
│                                        │
│  For each service:                    │
│    │                                  │
│    ├──► Build multi-platform image   │
│    │     (amd64 + arm64)              │
│    │                                  │
│    ├──► Security scan                │
│    │     • Trivy (vulnerabilities)   │
│    │     • Grype (CVEs)               │
│    │     • Dockle (best practices)   │
│    │                                  │
│    ├──► Generate SBOM                │
│    │                                  │
│    └──► Push to GHCR                 │
│          • Tags: latest, sha, version│
└───────────────────────────────────────┘
        │
        ▼
   All images pushed
        │
        └── YES ──► Trigger Deploy Dev
```

### 4. Development Deployment Flow

```
Docker images ready
        │
        ▼
┌───────────────────────────────────────┐
│        Deploy to Development          │
├───────────────────────────────────────┤
│  1. Validate K8s manifests            │
│      ├─ kubeval                       │
│      └─ helm lint                     │
│                                        │
│  2. Apply infrastructure              │
│      ├─ PostgreSQL                    │
│      ├─ Redis                         │
│      └─ RabbitMQ                      │
│                                        │
│  3. Run migrations                    │
│      └─ All services                  │
│                                        │
│  4. Deploy microservices              │
│      └─ Rolling update                │
│                                        │
│  5. Health checks                     │
│      └─ All endpoints                 │
│                                        │
│  6. Smoke tests                       │
│      └─ Basic functionality           │
└───────────────────────────────────────┘
        │
        ▼
   Deployment successful
        │
        └─► Send Slack notification
```

### 5. Staging Deployment Flow

```
Tag created (v*.rc*, v*.beta*)
        │
        ▼
┌───────────────────────────────────────┐
│       Pre-deployment Validation       │
│  • Version format check               │
│  • Docker images exist check          │
│  • K8s manifests validation           │
└───────────────────────────────────────┘
        │
        ▼
┌───────────────────────────────────────┐
│      Manual Approval Required         │
│      (staging-approval environment)   │
└───────────────────────────────────────┘
        │
    Approved?
        │
        └── YES
            │
            ▼
┌───────────────────────────────────────┐
│        Deploy to Staging              │
│  • Create/update secrets              │
│  • Deploy infrastructure              │
│  • Run migrations                     │
│  • Deploy all services                │
│  • Verify deployment                  │
└───────────────────────────────────────┘
            │
            ▼
┌───────────────────────────────────────┐
│      Comprehensive Testing            │
├───────────────────────────────────────┤
│  Parallel:                            │
│    ├─ Integration tests               │
│    ├─ Performance tests (k6)          │
│    │   • Load testing                 │
│    │   • Stress testing               │
│    │   • Threshold validation         │
│    └─ E2E tests (Playwright)          │
└───────────────────────────────────────┘
            │
        All passed?
            │
            └── YES ──► Ready for production
```

### 6. Production Deployment Flow

```
Release created (v*.*.*)
        │
        ▼
┌───────────────────────────────────────┐
│     Pre-production Checks             │
│  • Version validation (semver)        │
│  • Staging verification               │
│  • Security scan check                │
│  • Backup verification                │
└───────────────────────────────────────┘
        │
        ▼
┌───────────────────────────────────────┐
│   Production Approval Required        │
│   (2 approvers, 5 min wait time)      │
└───────────────────────────────────────┘
        │
    Approved?
        │
        └── YES
            │
            ▼
┌───────────────────────────────────────┐
│      Backup Production DB             │
└───────────────────────────────────────┘
            │
            ▼
       Strategy?
            │
    ┌───────┼───────┐
    ▼       ▼       ▼
┌────────┐ ┌────────┐ ┌────────┐
│ Blue-  │ │ Canary │ │Rolling │
│ Green  │ │        │ │        │
└────────┘ └────────┘ └────────┘

Blue-Green:
  1. Deploy to inactive environment
  2. Health checks on new environment
  3. Smoke tests
  4. Switch traffic (0% → 100%)
  5. Monitor for 5 minutes
  6. Scale down old environment

Canary:
  1. Deploy canary (10% traffic)
  2. Monitor for 10 minutes
  3. Increase to 50%
  4. Monitor for 10 minutes
  5. Complete rollout (100%)
  6. Cleanup canary

Rolling:
  1. Update pods gradually
  2. Validate each batch
  3. Continue or rollback
            │
            ▼
    Deployment OK?
            │
    ├── NO ──► Automatic Rollback
    │
    └── YES
        │
        ▼
┌───────────────────────────────────────┐
│    Post-deployment Verification       │
│  • Health checks                      │
│  • Monitoring validation              │
│  • Success notification               │
└───────────────────────────────────────┘
```

### 7. Security Scanning Flow (Daily)

```
Scheduled: 02:00 UTC Daily
        │
        ▼
┌───────────────────────────────────────┐
│         Security Scans (Parallel)     │
├───────────────────────────────────────┤
│                                        │
│  ┌────────────────────────────────┐  │
│  │   Dependency Scanning          │  │
│  │   • Snyk                       │  │
│  │   • Trivy (filesystem)         │  │
│  │   • OWASP Dependency Check     │  │
│  └────────────────────────────────┘  │
│                                        │
│  ┌────────────────────────────────┐  │
│  │   Container Scanning           │  │
│  │   • Trivy (images)             │  │
│  │   • Grype                      │  │
│  │   • Dockle                     │  │
│  └────────────────────────────────┘  │
│                                        │
│  ┌────────────────────────────────┐  │
│  │   Secret Scanning              │  │
│  │   • TruffleHog                 │  │
│  │   • Gitleaks                   │  │
│  │   • detect-secrets             │  │
│  └────────────────────────────────┘  │
│                                        │
│  ┌────────────────────────────────┐  │
│  │   SAST                         │  │
│  │   • CodeQL                     │  │
│  │   • SecurityCodeScan           │  │
│  └────────────────────────────────┘  │
│                                        │
│  ┌────────────────────────────────┐  │
│  │   IaC Scanning                 │  │
│  │   • Trivy (config)             │  │
│  │   • Checkov (K8s)              │  │
│  │   • tfsec (Terraform)          │  │
│  └────────────────────────────────┘  │
│                                        │
│  ┌────────────────────────────────┐  │
│  │   DAST (scheduled only)        │  │
│  │   • OWASP ZAP                  │  │
│  └────────────────────────────────┘  │
│                                        │
│  ┌────────────────────────────────┐  │
│  │   License Compliance           │  │
│  │   • Snyk                       │  │
│  │   • FOSSA                      │  │
│  └────────────────────────────────┘  │
└───────────────────────────────────────┘
        │
        ▼
   Generate report
        │
        ├──► Upload to Security tab
        │
        ├──► Create issue if critical
        │
        └──► Send Slack notification
```

## Environnements

### Development (dev)
- **Déploiement:** Automatique sur push main
- **Approbations:** Aucune
- **Tests:** Smoke tests basiques
- **Rollback:** Manuel
- **URL:** https://dev.maas.example.com

### Staging (staging)
- **Déploiement:** Manuel ou sur tag RC/Beta
- **Approbations:** 1 reviewer (platform lead)
- **Tests:** Intégration + Performance + E2E
- **Rollback:** Manuel
- **URL:** https://staging.maas.example.com

### Production (prod)
- **Déploiement:** Sur release uniquement
- **Approbations:** 2 reviewers (5 min wait)
- **Tests:** Post-deployment validation
- **Rollback:** Automatique sur échec
- **URL:** https://maas.example.com

## Métriques & SLOs

### CI Pipeline
- **SLO:** < 25 minutes
- **Success Rate:** > 95%
- **Coverage Threshold:** > 80%

### Déploiements
- **Dev:** < 15 minutes
- **Staging:** < 45 minutes
- **Production:** < 40 minutes
- **MTTR (Mean Time To Rollback):** < 5 minutes

### Sécurité
- **Critical Vulnerabilities:** 0 tolérés
- **High Vulnerabilities:** < 5
- **Scan Frequency:** Quotidien
- **Remediation Time:** < 48h (critical)

## Intégrations

### Services Externes
- **GitHub Container Registry (GHCR):** Stockage images Docker
- **SonarQube:** Analyse qualité code
- **Codecov:** Coverage reports
- **Snyk:** Security scanning
- **Slack:** Notifications
- **Kubernetes:** Orchestration

### Outils de Monitoring
- **Prometheus:** Métriques
- **Grafana:** Dashboards
- **Datadog/New Relic:** APM (optionnel)

## Secrets Management

### Stockage
- GitHub Secrets (environnement)
- Kubernetes Secrets (runtime)
- HashiCorp Vault (optionnel)

### Rotation
- **Database passwords:** Trimestriel
- **JWT secrets:** Annuel
- **API keys:** Selon fournisseur
- **Certificates:** Avant expiration

## Disaster Recovery

### Backups
- **Database:** Quotidien (retention: 30j)
- **Configuration:** Versionné dans Git
- **Images Docker:** GHCR (retention: 10 versions)

### Rollback Procedures
1. **Dev:** Re-déployer version précédente
2. **Staging:** Rollback manuel via kubectl
3. **Production:** Rollback automatique ou Blue-Green switch

## Best Practices Appliquées

### Security
- ✅ SAST/DAST scanning
- ✅ Secret scanning
- ✅ Container scanning
- ✅ Dependency scanning
- ✅ License compliance
- ✅ SBOM generation

### Quality
- ✅ Code coverage > 80%
- ✅ Code formatting enforcement
- ✅ SonarQube quality gates
- ✅ PR size limits
- ✅ Automated reviews

### DevOps
- ✅ GitOps principles
- ✅ Infrastructure as Code
- ✅ Immutable deployments
- ✅ Blue-Green deployment
- ✅ Canary releases
- ✅ Automated rollbacks

### Observability
- ✅ Comprehensive logging
- ✅ Health checks
- ✅ Metrics collection
- ✅ Distributed tracing
- ✅ Alerting

## Maintenance

### Régulier (Quotidien)
- Review des scans de sécurité
- Monitor des déploiements
- Review des PRs Dependabot

### Hebdomadaire
- Audit des workflows échoués
- Mise à jour des dépendances
- Review des métriques

### Mensuel
- Audit complet de sécurité
- Optimisation des workflows
- Review des coûts CI/CD

### Trimestriel
- Audit architectural
- Mise à jour majeure des actions
- Formation équipe

---

**Version:** 1.0.0
**Dernière mise à jour:** 2025-11-16
**Contact:** Platform Team
