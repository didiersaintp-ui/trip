# GitHub Actions Versions

Ce document liste toutes les GitHub Actions utilisées dans nos workflows avec leurs versions actuelles. Ceci facilite la maintenance et les mises à jour.

## Actions Principales

### Checkout & Setup

| Action | Version | Workflow(s) | Description |
|--------|---------|-------------|-------------|
| `actions/checkout@v4` | v4 | Tous | Clone le repository |
| `actions/setup-dotnet@v4` | v4 | ci.yml, quality-checks.yml, etc. | Setup .NET SDK |
| `azure/setup-kubectl@v4` | v4 | deploy-*.yml | Setup kubectl CLI |
| `actions/setup-node@v4` | v4 | deploy-staging.yml | Setup Node.js |

### Docker

| Action | Version | Workflow(s) | Description |
|--------|---------|-------------|-------------|
| `docker/setup-buildx-action@v3` | v3 | docker-build.yml | Setup Docker Buildx |
| `docker/login-action@v3` | v3 | docker-build.yml | Login to container registry |
| `docker/build-push-action@v5` | v5 | docker-build.yml | Build and push Docker images |
| `docker/metadata-action@v5` | v5 | docker-build.yml | Extract Docker metadata |

### Security Scanning

| Action | Version | Workflow(s) | Description |
|--------|---------|-------------|-------------|
| `github/codeql-action/init@v3` | v3 | ci.yml, security-scan.yml | Initialize CodeQL |
| `github/codeql-action/analyze@v3` | v3 | ci.yml, security-scan.yml | Analyze code with CodeQL |
| `github/codeql-action/upload-sarif@v3` | v3 | Tous les scans | Upload SARIF results |
| `aquasecurity/trivy-action@master` | master | docker-build.yml, security-scan.yml | Trivy security scanner |
| `snyk/actions/dotnet@master` | master | ci.yml, security-scan.yml | Snyk vulnerability scanner |
| `anchore/scan-action@v3` | v3 | docker-build.yml, security-scan.yml | Grype vulnerability scanner |
| `anchore/sbom-action@v0` | v0 | docker-build.yml | Generate SBOM |
| `trufflesecurity/trufflehog@main` | main | ci.yml, security-scan.yml | Secret scanning |
| `gitleaks/gitleaks-action@v2` | v2 | security-scan.yml | Git secret scanner |
| `bridgecrewio/checkov-action@master` | master | security-scan.yml | Infrastructure security |
| `aquasecurity/tfsec-action@v1.0.0` | v1.0.0 | security-scan.yml | Terraform security |
| `zaproxy/action-baseline@v0.10.0` | v0.10.0 | security-scan.yml | OWASP ZAP DAST |
| `dependency-check/Dependency-Check_Action@main` | main | security-scan.yml | OWASP Dependency Check |
| `fossas/fossa-action@main` | main | security-scan.yml | License compliance |

### Artifacts & Reports

| Action | Version | Workflow(s) | Description |
|--------|---------|-------------|-------------|
| `actions/upload-artifact@v4` | v4 | Tous | Upload workflow artifacts |
| `actions/download-artifact@v4` | v4 | ci.yml, docker-build.yml | Download artifacts |
| `codecov/codecov-action@v4` | v4 | ci.yml | Upload to Codecov |

### Notifications & Integrations

| Action | Version | Workflow(s) | Description |
|--------|---------|-------------|-------------|
| `slackapi/slack-github-action@v1` | v1 | deploy-*.yml, security-scan.yml | Send Slack notifications |
| `actions/github-script@v7` | v7 | Plusieurs | Run JavaScript in workflows |

### Package Management

| Action | Version | Workflow(s) | Description |
|--------|---------|-------------|-------------|
| `actions/cache@v4` | v4 | ci.yml | Cache dependencies |
| `actions/delete-package-versions@v5` | v5 | docker-build.yml | Cleanup old packages |

## Mise à Jour des Actions

### Process de Mise à Jour

1. **Vérifier les nouvelles versions**
   ```bash
   # Les actions sont automatiquement mises à jour par Dependabot
   # Voir .github/dependabot.yml
   ```

2. **Tester les mises à jour**
   - Créer une branche de test
   - Mettre à jour la version
   - Exécuter les workflows
   - Vérifier les logs

3. **Déployer progressivement**
   - Tester d'abord sur workflows non-critiques
   - Puis sur CI
   - Enfin sur déploiements

### Calendrier de Révision

- **Hebdomadaire**: Review des PRs Dependabot
- **Mensuel**: Audit complet des versions
- **Trimestriel**: Mise à jour majeure si nécessaire

## Actions par Workflow

### ci.yml
```yaml
- actions/checkout@v4
- actions/setup-dotnet@v4
- actions/cache@v4
- actions/upload-artifact@v4
- actions/download-artifact@v4
- codecov/codecov-action@v4
- github/codeql-action/*@v3
- snyk/actions/dotnet@master
- aquasecurity/trivy-action@master
- trufflesecurity/trufflehog@main
- actions/github-script@v7
```

### docker-build.yml
```yaml
- actions/checkout@v4
- docker/setup-buildx-action@v3
- docker/login-action@v3
- docker/metadata-action@v5
- docker/build-push-action@v5
- aquasecurity/trivy-action@master
- anchore/scan-action@v3
- anchore/sbom-action@v0
- github/codeql-action/upload-sarif@v3
- actions/upload-artifact@v4
- actions/download-artifact@v4
- actions/delete-package-versions@v5
```

### deploy-*.yml
```yaml
- actions/checkout@v4
- azure/setup-kubectl@v4
- actions/setup-dotnet@v4
- actions/setup-node@v4 (staging only)
- slackapi/slack-github-action@v1
- actions/upload-artifact@v4
```

### security-scan.yml
```yaml
- actions/checkout@v4
- actions/setup-dotnet@v4
- snyk/actions/dotnet@master
- aquasecurity/trivy-action@master
- dependency-check/Dependency-Check_Action@main
- github/codeql-action/*@v3
- trufflesecurity/trufflehog@main
- gitleaks/gitleaks-action@v2
- bridgecrewio/checkov-action@master
- aquasecurity/tfsec-action@v1.0.0
- zaproxy/action-baseline@v0.10.0
- fossas/fossa-action@main
- actions/upload-artifact@v4
- actions/github-script@v7
- slackapi/slack-github-action@v1
```

### quality-checks.yml
```yaml
- actions/checkout@v4
- actions/setup-dotnet@v4
- snyk/actions/dotnet@master
- actions/upload-artifact@v4
- actions/github-script@v7
```

## Breaking Changes à Surveiller

### actions/checkout
- v4: Nécessite Node.js 20
- Migration de v3 → v4: Généralement sans problème

### actions/setup-dotnet
- v4: Support .NET 8+
- Vérifier global.json pour compatibilité

### docker/build-push-action
- v5: Buildx requis
- Changements dans cache-from/cache-to

### github/codeql-action
- v3: CodeQL CLI mis à jour régulièrement
- Vérifier les nouvelles queries de sécurité

## Dépendances Critiques

Ces actions sont critiques et nécessitent une attention particulière lors des mises à jour:

1. **github/codeql-action** - Security scanning
2. **docker/build-push-action** - Image builds
3. **actions/checkout** - Utilisé partout
4. **snyk/actions** - Vulnerability scanning

## Ressources

- [GitHub Actions Marketplace](https://github.com/marketplace?type=actions)
- [Dependabot pour GitHub Actions](https://docs.github.com/en/code-security/dependabot/working-with-dependabot/keeping-your-actions-up-to-date-with-dependabot)
- [GitHub Actions versioning](https://github.com/actions/toolkit/blob/main/docs/action-versioning.md)

---

**Dernière révision:** 2025-11-16
**Prochain audit:** 2025-12-16
