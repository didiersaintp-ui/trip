# Guide de Démarrage Rapide - Application MaaS

Ce guide vous aidera à démarrer rapidement avec l'application MaaS (Mobility as a Service) en moins de 30 minutes.

## Table des Matières

1. [Prérequis](#prérequis)
2. [Installation](#installation)
3. [Démarrage Local](#démarrage-local)
4. [Vérification](#vérification)
5. [Premiers Pas](#premiers-pas)
6. [Troubleshooting](#troubleshooting)

## Prérequis

### Obligatoire

- **Docker Desktop** 4.25+ : [Télécharger](https://www.docker.com/products/docker-desktop)
- **Git** 2.40+ : [Télécharger](https://git-scm.com/)
- **Au minimum 16GB RAM** et **50GB d'espace disque**

### Optionnel (pour développement)

- **.NET 8 SDK** : [Télécharger](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Node.js 18+** : [Télécharger](https://nodejs.org/) (pour l'app mobile)
- **Visual Studio 2022** ou **JetBrains Rider** (IDE recommandés)
- **pgAdmin** ou **DBeaver** (administration PostgreSQL)

## Installation

### 1. Cloner le Repository

```bash
git clone https://github.com/votre-org/maas-app.git
cd maas-app
```

### 2. Configuration Rapide

Le script d'installation automatique va :
- Vérifier les prérequis
- Créer les fichiers de configuration
- Télécharger les dépendances
- Lancer l'infrastructure

```bash
cd infrastructure
chmod +x scripts/setup-local.sh
./scripts/setup-local.sh
```

### 3. Configuration Manuelle (Alternative)

Si vous préférez la configuration manuelle :

```bash
# Copier le fichier d'environnement
cp .env.example .env

# Éditer les variables (optionnel pour développement)
nano .env

# Lancer Docker Compose
cd infrastructure/docker
docker-compose up -d
```

## Démarrage Local

### Option A : Tout-en-un avec Docker (Recommandé pour débutants)

```bash
# Depuis la racine du projet
cd infrastructure/docker
docker-compose up -d

# Vérifier que tous les services démarrent
docker-compose ps
```

**Temps de démarrage** : 3-5 minutes

### Option B : Services .NET en local + Infrastructure Docker (Pour développement)

```bash
# 1. Lancer uniquement l'infrastructure
cd infrastructure/docker
docker-compose up -d postgresql redis rabbitmq

# 2. Appliquer les migrations
cd ../scripts
./migrate-databases.sh

# 3. Lancer un service .NET
cd ../../src/Services/UserService/UserService.API
dotnet run

# Dans un autre terminal, lancer un autre service
cd src/Services/RoutingService/RoutingService.API
dotnet run
```

## Vérification

### 1. Vérifier les Services

```bash
# Liste des conteneurs actifs
docker ps

# Logs d'un service spécifique
docker logs maas-user-service

# Santé de tous les services
docker-compose ps
```

### 2. Accéder aux Interfaces Web

Ouvrez votre navigateur et accédez à :

| Service | URL | Credentials |
|---------|-----|-------------|
| **Grafana** (Monitoring) | http://localhost:3000 | admin / changeme123! |
| **Prometheus** | http://localhost:9090 | - |
| **Jaeger** (Tracing) | http://localhost:16686 | - |
| **pgAdmin** (PostgreSQL) | http://localhost:5050 | admin@maas.com / admin |
| **Redis Commander** | http://localhost:8081 | - |
| **RabbitMQ Management** | http://localhost:15672 | guest / guest |

### 3. Vérifier les APIs

```bash
# API UserService (Swagger)
curl http://localhost:5001/swagger/index.html

# API RoutingService
curl http://localhost:5002/swagger/index.html

# API GeocodingService
curl http://localhost:5003/swagger/index.html

# Health checks
curl http://localhost:5001/health
curl http://localhost:5002/health
curl http://localhost:5003/health
```

### 4. Tester les Services

```bash
# Test rapide de l'API UserService
curl -X POST http://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "Password123!",
    "firstName": "Test",
    "lastName": "User"
  }'

# Test recherche d'adresse (GeocodingService)
curl -X POST http://localhost:5003/api/geocoding/search \
  -H "Content-Type: application/json" \
  -d '{
    "query": "1 rue de Rivoli, Paris",
    "limit": 5
  }'
```

## Premiers Pas

### 1. Explorer les APIs avec Swagger

Chaque microservice expose une documentation Swagger interactive :

- **UserService** : http://localhost:5001/swagger
- **RoutingService** : http://localhost:5002/swagger
- **GeocodingService** : http://localhost:5003/swagger
- **BookingService** : http://localhost:5004/swagger
- **PaymentService** : http://localhost:5006/swagger
- **NotificationService** : http://localhost:5005/swagger
- **RealtimeService** : http://localhost:5050/swagger
- **DataIngestor** : http://localhost:5007/swagger

### 2. Créer un Utilisateur

```bash
curl -X POST http://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "john.doe@example.com",
    "password": "SecurePassword123!",
    "firstName": "John",
    "lastName": "Doe",
    "phoneNumber": "+33612345678"
  }'
```

Réponse :
```json
{
  "userId": "a1b2c3d4-...",
  "email": "john.doe@example.com",
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "def50200..."
}
```

### 3. Rechercher un Itinéraire

```bash
# 1. D'abord, géocoder les adresses
curl -X POST http://localhost:5003/api/geocoding/search \
  -H "Content-Type: application/json" \
  -d '{"query": "Gare du Nord, Paris"}'

# 2. Puis calculer l'itinéraire
curl -X POST http://localhost:5002/api/routing/plan \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "from": {"latitude": 48.8809, "longitude": 2.3553},
    "to": {"latitude": 48.8566, "longitude": 2.3522},
    "departureTime": "2024-11-16T14:00:00Z",
    "modes": ["WALK", "BUS", "METRO", "TRAIN"],
    "profile": "Fastest"
  }'
```

### 4. Importer des Données GTFS

```bash
# Créer un feed GTFS
curl -X POST http://localhost:5007/api/gtfsfeeds \
  -H "Content-Type: application/json" \
  -d '{
    "name": "RATP Paris",
    "url": "https://data.iledefrance-mobilites.fr/explore/dataset/offre-horaires-tc-gtfs-idfm/files/.../download/",
    "autoUpdate": true
  }'

# Importer le feed
curl -X POST http://localhost:5007/api/gtfsfeeds/{feedId}/import
```

### 5. Consulter les Dashboards

Grafana est préconfiguré avec 8 dashboards :

1. **Overview** : Vue d'ensemble de la plateforme
2. **Microservices** : Métriques par service (RED method)
3. **Databases** : PostgreSQL monitoring
4. **Redis** : Cache performance
5. **RabbitMQ** : Message queue
6. **API Performance** : Latence et throughput
7. **Business Metrics** : KPIs métier
8. **SLO Dashboard** : Service Level Objectives

Accès : http://localhost:3000

### 6. Application Mobile (Optionnel)

```bash
cd src/Mobile

# Installer les dépendances
npm install

# iOS (nécessite macOS + Xcode)
cd ios && pod install && cd ..
npm run ios

# Android (nécessite Android Studio + SDK)
npm run android
```

## Troubleshooting

### Problème : Les conteneurs ne démarrent pas

```bash
# Vérifier les logs
docker-compose logs

# Redémarrer un service spécifique
docker-compose restart user-service

# Rebuild complet
docker-compose down
docker-compose up --build -d
```

### Problème : Erreur de connexion à PostgreSQL

```bash
# Vérifier que PostgreSQL est bien démarré
docker ps | grep postgres

# Vérifier les logs
docker logs maas-postgres

# Recréer la base
docker-compose down -v
docker-compose up -d postgresql
sleep 10  # Attendre le démarrage
./scripts/migrate-databases.sh
```

### Problème : Port déjà utilisé

```bash
# Trouver quel processus utilise le port 5001
lsof -i :5001  # macOS/Linux
netstat -ano | findstr :5001  # Windows

# Modifier le port dans docker-compose.yml ou tuer le processus
```

### Problème : Manque de mémoire

```bash
# Augmenter la mémoire Docker (Settings > Resources)
# Minimum recommandé : 8GB
# Optimal : 16GB

# Libérer de la mémoire
docker system prune -a
```

### Problème : Migrations échouent

```bash
# Appliquer manuellement les migrations
cd src/Services/UserService/UserService.Infrastructure
dotnet ef database update

# Ou depuis un conteneur
docker exec -it maas-user-service dotnet ef database update
```

## Commandes Utiles

```bash
# Arrêter tous les services
docker-compose down

# Arrêter et supprimer les volumes (⚠️ perte de données)
docker-compose down -v

# Voir les logs en temps réel
docker-compose logs -f

# Voir les logs d'un service spécifique
docker-compose logs -f user-service

# Rebuild un service
docker-compose up -d --build user-service

# Exécuter une commande dans un conteneur
docker exec -it maas-user-service bash

# Lister tous les containers
docker ps -a

# Utilisation des ressources
docker stats
```

## Prochaines Étapes

1. **Lire la documentation** : [README.md](README.md)
2. **Explorer l'architecture** : [docs/ADR/](docs/ADR/)
3. **Contribuer** : [CONTRIBUTING.md](CONTRIBUTING.md)
4. **Configurer votre IDE** : Voir les guides spécifiques
5. **Rejoindre Slack** : #maas-dev

## Ressources

- **Documentation API** : http://localhost:5001/swagger (et autres services)
- **Monitoring** : http://localhost:3000 (Grafana)
- **Tracing** : http://localhost:16686 (Jaeger)
- **Database** : localhost:5432 (PostgreSQL)
- **Cache** : localhost:6379 (Redis)
- **Message Queue** : localhost:5672 (RabbitMQ)

## Support

- **Issues GitHub** : [Issues](https://github.com/votre-org/maas-app/issues)
- **Discussions** : [Discussions](https://github.com/votre-org/maas-app/discussions)
- **Email** : dev@maas-project.fr
- **Slack** : #maas-help

---

**Bon développement ! 🚀**
