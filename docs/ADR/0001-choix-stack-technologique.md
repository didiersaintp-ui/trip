# ADR-0001 : Choix de la Stack Technologique

## Statut
Accepté

## Contexte
Nous devons choisir les technologies qui constitueront le socle technique de l'application MaaS. Les critères de décision sont :
- Open-source et sans vendor lock-in
- Maturité et support communautaire
- Performance et scalabilité
- Facilité de déploiement cloud-agnostique
- Écosystème et disponibilité des développeurs

## Décision

### Backend
- **.NET 8** : Framework open-source performant, support multi-plateformes, excellente intégration avec les outils d'observabilité
- **C# 12** : Langage moderne avec pattern matching, nullable reference types, records
- **ASP.NET Core** : Framework web performant avec support natif d'OpenAPI/Swagger

### Bases de données
- **PostgreSQL 16** : Base de données relationnelle open-source robuste, conforme ACID
- **PostGIS 3.4** : Extension spatiale pour PostgreSQL, indispensable pour les données géographiques
- **Redis 7** : Cache en mémoire ultra-rapide pour les données temps réel et les sessions
- **RabbitMQ 3.12** : Message broker AMQP pour la communication asynchrone entre services

### Orchestration et Infrastructure
- **Kubernetes** : Standard de facto pour l'orchestration de conteneurs
- **Docker** : Conteneurisation pour garantir la portabilité
- **Helm** : Gestionnaire de packages pour Kubernetes
- **Terraform** : Infrastructure as Code cloud-agnostique

### Observabilité
- **OpenTelemetry** : Standard ouvert pour les traces distribuées, métriques et logs
- **Prometheus** : Collecte de métriques time-series
- **Grafana** : Visualisation des métriques et logs
- **Loki** : Agrégation de logs optimisée pour Kubernetes
- **Jaeger** : Traçage distribué des requêtes

### Moteurs de Routage
- **OpenTripPlanner (OTP)** : Calcul d'itinéraires multimodaux (transports en commun + marche + vélo)
- **OSRM (Open Source Routing Machine)** : Calcul ultra-rapide d'itinéraires routiers

## Conséquences

### Positives
- Aucune dépendance à un fournisseur cloud spécifique
- Coûts de licensing nuls (100% open-source)
- Grande communauté et support
- Performance de classe enterprise

### Négatives
- Complexité opérationnelle de Kubernetes (nécessite expertise DevOps/SRE)
- Courbe d'apprentissage pour l'écosystème complet

## Alternatives Considérées
- **Node.js/TypeScript** : Rejeté car moins performant pour les calculs intensifs et moins mature pour les microservices enterprise
- **Java/Spring Boot** : Performant mais verbeux, empreinte mémoire plus importante
- **Go** : Excellent pour les microservices mais écosystème moins riche pour le domaine métier
