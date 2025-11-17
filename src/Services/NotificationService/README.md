# NotificationService

Microservice de gestion des notifications push, email et abonnements pour la plateforme MaaS.

## Fonctionnalités

### Notifications Push
- **iOS**: Via Firebase Cloud Messaging (FCM) qui gère APNS
- **Android**: Via Firebase Cloud Messaging (FCM)
- **Web**: Web Push via FCM

### Notifications Email
- Envoi via SMTP (MailKit)
- Templates HTML personnalisables
- Support de SendGrid, AWS SES, ou tout serveur SMTP

### Types de Notifications
- **Alertes** (Alert): Perturbations, incidents, urgences
- **Rappels** (Reminder): Départs imminents, réservations à venir
- **Confirmations** (Confirmation): Réservations, paiements
- **Alertes de retard** (DelayAlert): Retards en temps réel
- **Promotions** (Promotion): Offres commerciales
- **Mises à jour** (Update): Nouvelles fonctionnalités

### Abonnements
- Abonnement à une ligne de transport
- Abonnement à une station
- Abonnement à une zone géographique
- Abonnement à un trajet favori
- Abonnement à un opérateur
- Filtres personnalisables par abonnement

### Gestion des Devices
- Enregistrement de tokens FCM/APNS
- Support iOS, Android, Web, Huawei
- Préférences de notifications par device
- Quiet hours (heures silencieuses)
- Gestion des devices inactifs

### Fonctionnalités Avancées
- **Retry automatique**: Avec backoff exponentiel
- **Rate limiting**: Protection contre le spam
- **Déduplication**: Éviter les envois multiples
- **Analytics**: Taux de delivery, taux de clic
- **Quiet hours**: Pas de notifications la nuit (sauf urgences)
- **Priorités**: Low, Normal, High, Urgent
- **Expiration**: Notifications avec date d'expiration
- **Batch sending**: Envoi en masse optimisé
- **Background processing**: Queue asynchrone de traitement

## Architecture

```
NotificationService/
├── NotificationService.API/          # API REST
│   ├── Controllers/
│   │   ├── NotificationsController.cs
│   │   ├── DevicesController.cs
│   │   └── SubscriptionsController.cs
│   ├── Program.cs
│   └── appsettings.json
│
├── NotificationService.Application/  # CQRS + Business Logic
│   ├── Commands/
│   ├── Queries/
│   ├── Handlers/
│   ├── DTOs/
│   ├── Validators/
│   └── Templates/
│
├── NotificationService.Domain/       # Entités + Interfaces
│   ├── Entities/
│   │   ├── Notification.cs
│   │   ├── Device.cs
│   │   └── Subscription.cs
│   ├── ValueObjects/
│   ├── Events/
│   ├── Repositories/
│   └── Services/
│
└── NotificationService.Infrastructure/ # Implémentations
    ├── Persistence/
    │   ├── NotificationDbContext.cs
    │   └── Configurations/
    ├── Repositories/
    ├── Push/
    │   └── FcmService.cs
    ├── Email/
    │   └── SmtpEmailService.cs
    └── BackgroundServices/
        ├── NotificationQueueProcessor.cs
        └── CleanupService.cs
```

## API Endpoints

### Notifications
- `POST /api/notifications/send` - Envoyer une notification
- `POST /api/notifications/send-bulk` - Envoi en masse
- `GET /api/notifications/{id}` - Récupérer une notification
- `GET /api/notifications/user/{userId}` - Notifications d'un utilisateur
- `POST /api/notifications/{id}/clicked` - Marquer comme cliquée
- `GET /api/notifications/user/{userId}/stats` - Statistiques

### Devices
- `POST /api/devices/register` - Enregistrer un device
- `DELETE /api/devices/{deviceId}` - Désenregistrer
- `PUT /api/devices/{deviceId}/preferences` - Mettre à jour les préférences
- `GET /api/devices/user/{userId}` - Devices d'un utilisateur

### Subscriptions
- `POST /api/subscriptions/route/{routeId}` - S'abonner à une ligne
- `POST /api/subscriptions` - Créer un abonnement
- `DELETE /api/subscriptions/{id}` - Supprimer un abonnement
- `GET /api/subscriptions/user/{userId}` - Abonnements d'un utilisateur

### Health
- `GET /health` - Health check simple
- `GET /api/health/detailed` - Health check détaillé

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "NotificationDb": "Host=postgres;Database=maas_notifications;Username=postgres;Password=postgres",
    "Redis": "redis:6379"
  },
  "Email": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": "587",
    "UseSsl": "true",
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromAddress": "noreply@maas.fr",
    "FromName": "MaaS Notifications"
  },
  "Firebase": {
    "CredentialsFile": "firebase-credentials.json"
  }
}
```

### Firebase Setup

1. Créer un projet Firebase: https://console.firebase.google.com
2. Télécharger le fichier de credentials JSON
3. Placer le fichier `firebase-credentials.json` à la racine du projet API
4. Le fichier sera utilisé pour l'authentification FCM

### Variables d'environnement

```bash
ConnectionStrings__NotificationDb=Host=postgres;Database=maas_notifications;...
ConnectionStrings__Redis=redis:6379
Email__SmtpHost=smtp.gmail.com
Email__SmtpPort=587
Email__Username=your-email@gmail.com
Email__Password=your-password
```

## Démarrage

### Docker Compose

```yaml
notificationservice:
  build:
    context: ./src/Services/NotificationService
    dockerfile: Dockerfile
  ports:
    - "5005:80"
  environment:
    - ASPNETCORE_ENVIRONMENT=Development
    - ConnectionStrings__NotificationDb=Host=postgres;Database=maas_notifications;Username=postgres;Password=postgres
    - ConnectionStrings__Redis=redis:6379
  volumes:
    - ./firebase-credentials.json:/app/firebase-credentials.json:ro
  depends_on:
    - postgres
    - redis
```

### Local Development

```bash
# Restore dependencies
dotnet restore

# Run migrations
cd NotificationService.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../NotificationService.API
dotnet ef database update --startup-project ../NotificationService.API

# Run the API
cd ../NotificationService.API
dotnet run
```

## Base de données

### Tables principales

- **notifications**: Stocke toutes les notifications envoyées
- **devices**: Tokens des devices pour push notifications
- **subscriptions**: Abonnements des utilisateurs

### Migrations

```bash
# Créer une migration
dotnet ef migrations add MigrationName --project NotificationService.Infrastructure --startup-project NotificationService.API

# Appliquer les migrations
dotnet ef database update --project NotificationService.Infrastructure --startup-project NotificationService.API
```

## Background Services

### NotificationQueueProcessor
- Traite la queue de notifications en attente
- Envoie les notifications aux devices
- Gère les retries automatiques
- S'exécute toutes les 10 secondes

### CleanupService
- Nettoie les anciennes notifications (>90 jours)
- Supprime les devices inactifs (>6 mois)
- Supprime les abonnements expirés
- S'exécute quotidiennement

## Sécurité

- **Rate Limiting**: Protection contre le spam (20 req/min pour send)
- **Validation**: FluentValidation sur toutes les commandes
- **Token Validation**: Validation des tokens FCM avant enregistrement
- **Opt-out**: Respect du désabonnement utilisateur
- **RGPD**: Support export et suppression des données

## Monitoring

### Logs
- Logs dans `/app/logs` avec rotation quotidienne
- Format structuré avec Serilog
- Niveaux: Debug, Information, Warning, Error

### Metrics (à implémenter)
- Nombre de notifications envoyées
- Taux de delivery
- Taux de clic
- Temps de traitement
- Erreurs par type

## Exemples d'utilisation

### Envoyer une notification

```bash
curl -X POST http://localhost:5005/api/notifications/send \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "user-guid",
    "type": "Alert",
    "priority": "High",
    "title": "Perturbation Ligne 1",
    "body": "Trafic interrompu suite à un incident technique",
    "imageUrl": "https://example.com/image.jpg",
    "actionUrl": "maas://alerts/123"
  }'
```

### Enregistrer un device

```bash
curl -X POST http://localhost:5005/api/devices/register \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "user-guid",
    "token": "fcm-device-token",
    "platform": "Android",
    "deviceModel": "Samsung Galaxy S23",
    "osVersion": "Android 14",
    "appVersion": "1.0.0",
    "language": "fr"
  }'
```

### S'abonner à une ligne

```bash
curl -X POST http://localhost:5005/api/subscriptions/route/line-1 \
  -H "Content-Type: application/json" \
  -d '{
    "userId": "user-guid",
    "routeName": "Ligne 1 - La Défense / Château de Vincennes",
    "filters": {
      "receiveDisruptionAlerts": true,
      "receiveDelayAlerts": true,
      "minDelayThresholdMinutes": 5
    }
  }'
```

## Intégrations

### Realtime-Service
- Écoute les événements d'alertes en temps réel
- Crée automatiquement des notifications pour les abonnés
- Webhook: `POST /webhooks/realtime/alert`

### Booking-Service
- Écoute les événements de réservation
- Envoie des confirmations et rappels
- Webhook: `POST /webhooks/booking/created`

## Packages utilisés

- **FirebaseAdmin** (2.4.0): SDK Firebase pour FCM
- **MailKit** (4.3.0): Envoi d'emails SMTP
- **MediatR** (12.2.0): CQRS pattern
- **FluentValidation** (11.9.0): Validation
- **AutoMapper** (12.0.1): Mapping DTOs
- **Polly** (8.2.0): Resilience et retry
- **Npgsql.EntityFrameworkCore.PostgreSQL** (8.0.0): PostgreSQL
- **AspNetCoreRateLimit** (5.0.0): Rate limiting
- **Serilog** (8.0.0): Logging

## TODO / Améliorations futures

- [ ] Support des notifications SMS via Twilio
- [ ] Support de Huawei Push Kit (HMS)
- [ ] Templates d'emails plus riches avec Razor
- [ ] Dashboard d'analytics en temps réel
- [ ] A/B testing de notifications
- [ ] Segmentation avancée des utilisateurs
- [ ] Support multilingue automatique
- [ ] Webhooks pour événements de notification
- [ ] Export RGPD des données utilisateur
- [ ] Notifications in-app (WebSocket)

## License

Copyright © 2024 MaaS France
