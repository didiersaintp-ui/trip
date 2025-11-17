# Guide de Contribution

Merci de votre intérêt pour contribuer à l'application MaaS ! Ce document fournit des guidelines pour contribuer au projet.

## Code of Conduct

En participant à ce projet, vous acceptez de respecter notre [Code de Conduite](CODE_OF_CONDUCT.md).

## Comment Contribuer

### Signaler des Bugs

1. Vérifiez que le bug n'a pas déjà été signalé dans les [Issues](../../issues)
2. Utilisez le template "Bug Report" pour créer une nouvelle issue
3. Incluez autant de détails que possible :
   - Version du logiciel
   - Étapes pour reproduire
   - Comportement attendu vs observé
   - Logs et screenshots

### Proposer des Fonctionnalités

1. Vérifiez qu'une feature request similaire n'existe pas déjà
2. Utilisez le template "Feature Request"
3. Expliquez clairement :
   - Le problème que la fonctionnalité résout
   - La solution proposée
   - Les alternatives envisagées
   - L'impact business

### Soumettre des Pull Requests

#### Workflow

1. **Fork** le repository
2. **Créez une branche** depuis `develop` :
   ```bash
   git checkout -b feature/ma-fonctionnalite
   # ou
   git checkout -b fix/mon-correctif
   ```

3. **Développez** votre fonctionnalité ou correctif
4. **Testez** votre code (tests unitaires et d'intégration)
5. **Commitez** vos changements :
   ```bash
   git commit -m "feat: ajout de la fonctionnalité X"
   ```
6. **Poussez** vers votre fork :
   ```bash
   git push origin feature/ma-fonctionnalite
   ```
7. **Ouvrez une Pull Request** vers `develop`

#### Convention de Nommage des Branches

- `feature/` : Nouvelles fonctionnalités
- `fix/` : Corrections de bugs
- `hotfix/` : Corrections urgentes en production
- `refactor/` : Refactoring sans changement fonctionnel
- `docs/` : Documentation uniquement
- `test/` : Ajout ou modification de tests
- `chore/` : Maintenance, dépendances, config

#### Convention de Commit

Nous utilisons [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>(<scope>): <description>

[corps optionnel]

[footer optionnel]
```

**Types** :
- `feat`: Nouvelle fonctionnalité
- `fix`: Correction de bug
- `docs`: Documentation
- `style`: Formatage, point-virgules manquants, etc.
- `refactor`: Refactoring de code
- `perf`: Amélioration de performance
- `test`: Ajout ou modification de tests
- `chore`: Maintenance, dépendances
- `ci`: CI/CD
- `build`: Build system

**Exemples** :
```bash
feat(routing): ajoute calcul d'itinéraire multimodal
fix(auth): corrige la validation du token JWT
docs(api): met à jour la documentation Swagger
refactor(booking): simplifie la logique de réservation
perf(geocoding): optimise le cache Redis
test(payment): ajoute tests Stripe webhooks
```

#### Standards de Code

**C# / .NET**
- Suivre les [conventions Microsoft](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- Utiliser `.editorconfig` fourni
- Code coverage minimum: 80%
- Tous les warnings doivent être corrigés
- Utiliser `dotnet format` avant de commiter

**TypeScript / React Native**
- Suivre [Airbnb JavaScript Style Guide](https://github.com/airbnb/javascript)
- Utiliser ESLint et Prettier (configs fournies)
- Types stricts (`strict: true` dans tsconfig)
- Composants fonctionnels avec hooks

**SQL**
- Utiliser Entity Framework Core Migrations
- Jamais de SQL brut (sauf optimisations spécifiques)
- Nommer les migrations de manière descriptive

#### Checklist PR

Avant de soumettre votre PR, assurez-vous que :

- [ ] Le code suit les standards du projet
- [ ] Tous les tests passent (`dotnet test`)
- [ ] Le code coverage est ≥ 80%
- [ ] La documentation est à jour
- [ ] Les migrations sont incluses si nécessaire
- [ ] Aucune vulnérabilité de sécurité
- [ ] Le template PR est rempli complètement
- [ ] Les commits suivent la convention
- [ ] Le code est formatté (`dotnet format`)

#### Review Process

1. Au moins **2 reviewers** doivent approuver la PR
2. Toutes les conversations doivent être résolues
3. Les CI checks doivent passer (build, tests, quality, security)
4. Les guidelines de contribution doivent être respectées

## Architecture

### Principes

- **Clean Architecture** : Séparation Domain/Application/Infrastructure/API
- **DDD (Domain-Driven Design)** : Aggregate Roots, Entities, Value Objects, Domain Events
- **CQRS** : Commandes et Queries séparées avec MediatR
- **Event-Driven** : Communication asynchrone via RabbitMQ

### Structure des Microservices

```
ServiceName/
├── ServiceName.Domain/       # Entités, Value Objects, Interfaces
├── ServiceName.Application/  # Commands, Queries, Handlers, DTOs
├── ServiceName.Infrastructure/ # Implémentations, Repositories
└── ServiceName.API/          # Controllers, Program.cs
```

### Tests

- **Tests unitaires** : Domain et Application layers
- **Tests d'intégration** : Infrastructure et API layers
- **Tests E2E** : Scénarios critiques

```bash
# Tous les tests
dotnet test

# Avec coverage
dotnet test /p:CollectCoverage=true /p:CoverageReportFormat=opencover
```

## Configuration de l'Environnement de Développement

### Prérequis

- .NET 8 SDK
- Docker Desktop
- Node.js 18+ (pour l'app mobile)
- Visual Studio 2022 ou Rider (recommandé)
- Git
- PostgreSQL (optionnel, Docker suffit)

### Setup Local

```bash
# 1. Cloner le repo
git clone <repo-url>
cd trip

# 2. Restaurer les dépendances
dotnet restore

# 3. Lancer l'infrastructure
cd infrastructure
./scripts/setup-local.sh

# 4. Appliquer les migrations
./scripts/migrate-databases.sh

# 5. Lancer un service
cd ../src/Services/UserService/UserService.API
dotnet run
```

## Documentation

- **Architecture Decisions** : Documenter dans `docs/ADR/`
- **API** : Utiliser Swagger/OpenAPI (auto-généré)
- **Code** : Commenter les sections complexes
- **README** : Mettre à jour si changements majeurs

## Sécurité

### Signaler une Vulnérabilité

🚨 **NE PAS** créer d'issue publique pour les vulnérabilités de sécurité.

Envoyez un email à : security@maas-project.fr

Voir [SECURITY.md](SECURITY.md) pour plus de détails.

### Guidelines Sécurité

- Jamais de credentials ou secrets dans le code
- Utiliser HashiCorp Vault ou Kubernetes Secrets
- Validation de toutes les entrées utilisateur
- Sanitization des données
- HTTPS obligatoire
- Conformité RGPD

## Licensing

En contribuant à ce projet, vous acceptez que vos contributions soient sous la même licence que le projet (voir [LICENSE](LICENSE)).

## Questions ?

- **Slack** : #maas-dev
- **Email** : dev@maas-project.fr
- **Discussions** : GitHub Discussions

## Ressources

- [Clean Architecture](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures#clean-architecture)
- [DDD](https://martinfowler.com/bliki/DomainDrivenDesign.html)
- [CQRS](https://martinfowler.com/bliki/CQRS.html)
- [MediatR](https://github.com/jbogard/MediatR)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)

---

**Merci pour votre contribution ! 🚀**
