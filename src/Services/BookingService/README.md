# Booking Service

Microservice de gestion des réservations de trajets multimodaux pour la plateforme Trip.

## Architecture

Le service suit une architecture **Clean Architecture** avec **Domain-Driven Design (DDD)** :

- **BookingService.Domain** : Entités, value objects, domain events, interfaces
- **BookingService.Application** : Commands, queries, handlers, DTOs, validators, sagas
- **BookingService.Infrastructure** : Implémentations (DbContext, repositories, services externes)
- **BookingService.API** : Controllers, endpoints REST

## Fonctionnalités

### Gestion des réservations
- Création de réservation pour itinéraire multimodal
- Support de plusieurs passagers (max 9) avec différents types (adulte, enfant, senior, étudiant, etc.)
- Machine à états pour le cycle de vie : Pending → Confirmed → Completed / Cancelled / Expired
- Expiration automatique des réservations non payées après 15 minutes
- Politique de remboursement basée sur le délai d'annulation

### Génération de billets
- Génération de QR codes pour validation
- Billets PDF téléchargeables
- Intégration Apple Wallet (format .pkpass)
- Intégration Google Wallet
- Support des passes dématérialisées

### Saga Pattern
- Orchestration du workflow réservation → paiement → confirmation
- Gestion des événements de paiement (PaymentCompleted, PaymentFailed)
- Compensation automatique en cas d'échec

### Intégrations
- **SNCF Connect API** (stub - nécessite partenariat)
- **Apple Wallet** (génération de passes)
- **Google Wallet** (génération de passes)
- **Event Bus** (RabbitMQ) pour communication asynchrone

## API Endpoints

### Créer une réservation
```http
POST /api/bookings
Content-Type: application/json

{
  "userId": "guid",
  "routeId": "guid",
  "departureTime": "2024-12-25T10:00:00Z",
  "arrivalTime": "2024-12-25T14:30:00Z",
  "origin": "Paris Gare de Lyon",
  "destination": "Lyon Part-Dieu",
  "totalPrice": 89.90,
  "currency": "EUR",
  "routeDetailsJson": "{...}",
  "passengers": [
    {
      "firstName": "John",
      "lastName": "Doe",
      "email": "john.doe@example.com",
      "dateOfBirth": "1990-01-01",
      "type": "Adult"
    }
  ]
}
```

### Lister les réservations
```http
GET /api/bookings?userId=guid
```

### Obtenir une réservation
```http
GET /api/bookings/{id}
```

### Annuler une réservation
```http
PUT /api/bookings/{id}/cancel
Content-Type: application/json

{
  "reason": "User requested cancellation"
}
```

### Obtenir un billet
```http
GET /api/bookings/{id}/ticket?passengerId=guid
```

### Télécharger le billet PDF
```http
GET /api/bookings/{id}/ticket/pdf?passengerId=guid
```

### Apple Wallet
```http
GET /api/bookings/{id}/tickets/{ticketId}/apple-wallet
```

### Google Wallet
```http
GET /api/bookings/{id}/tickets/{ticketId}/google-wallet
```

## Modèle de données

### Booking (Aggregate Root)
- Id, BookingReference, UserId, RouteId
- Status (Pending, Confirmed, Cancelled, Completed, Expired)
- Dates (CreatedAt, ConfirmedAt, CancelledAt, ExpiresAt, DepartureTime, ArrivalTime)
- Origin, Destination, TotalPrice, Currency
- RouteDetailsJson, PaymentId, RefundAmount
- Collections : Passengers, Tickets

### Passenger
- Id, FirstName, LastName, Email, PhoneNumber
- DateOfBirth, Type (Adult, Child, Senior, Student, Infant, Youth, Disabled)
- DiscountCardNumber

### Ticket
- Id, TicketNumber, QrCode
- ValidFrom, ValidUntil, IsActivated
- AppleWalletPassId, GoogleWalletPassId

### QrCode (Value Object)
- Value, GeneratedAt, ExpiresAt

## Domain Events

- **BookingCreatedEvent** : Publié lors de la création d'une réservation
- **BookingConfirmedEvent** : Publié après confirmation du paiement
- **BookingCancelledEvent** : Publié lors de l'annulation

## Politique d'annulation

| Délai avant départ | Remboursement |
|-------------------|---------------|
| > 24h             | 90%           |
| 12h - 24h         | 50%           |
| 6h - 12h          | 25%           |
| < 6h              | 0%            |

## Technologies

- **.NET 8**
- **Entity Framework Core 8** (PostgreSQL)
- **MediatR** (CQRS)
- **FluentValidation**
- **AutoMapper**
- **QRCoder** (génération QR codes)
- **Polly** (resilience et retry policies)
- **Newtonsoft.Json** (sérialisation wallet passes)

## Configuration

### Variables d'environnement

```env
ConnectionStrings__DefaultConnection=Host=postgres;Database=bookingdb;Username=postgres;Password=***
EventBus__ConnectionString=amqp://guest:guest@rabbitmq:5672
SncfConnect__BaseUrl=https://api.sncf.com
SncfConnect__ApiKey=***
AppleWallet__PassTypeIdentifier=pass.com.trip.booking
AppleWallet__TeamIdentifier=***
GoogleWallet__IssuerId=***
```

## Démarrage

### Avec Docker Compose
```bash
cd src/Services/BookingService
docker-compose up -d
```

Le service sera accessible sur http://localhost:5003

### Développement local
```bash
# Restaurer les dépendances
dotnet restore

# Appliquer les migrations
dotnet ef database update --project BookingService.Infrastructure --startup-project BookingService.API

# Démarrer le service
dotnet run --project BookingService.API
```

## Base de données

Le service utilise PostgreSQL avec les tables :
- **Bookings** : Réservations
- **Passengers** : Passagers
- **Tickets** : Billets

Les migrations EF Core sont appliquées automatiquement au démarrage en développement.

## Saga : Booking-Payment Workflow

```
1. User creates booking → Status: Pending (ExpiresAt: +15min)
2. BookingCreatedEvent published
3. Payment Service receives event, creates payment session
4. User completes payment
   ├─ Success → PaymentCompletedEvent
   │   └─ BookingService confirms booking, generates tickets
   └─ Failure → PaymentFailedEvent
       └─ BookingService cancels booking
5. If timeout (15min) → Booking marked as Expired
```

## Wallet Integration

### Apple Wallet
Le service génère des fichiers `.pkpass` conformes au format PassKit d'Apple.
**Pré-requis production :**
- Apple Developer account
- Pass Type ID enregistré
- Certificats de signature
- Images (icon.png, logo.png, background.png)

### Google Wallet
Le service génère des JWT signés pour Google Wallet API.
**Pré-requis production :**
- Google Cloud project
- Google Wallet API activée
- Service account avec permissions
- Issuer ID

## TODO / Production Readiness

- [ ] Implémenter l'authentification JWT
- [ ] Ajouter l'autorisation (policies basées sur userId)
- [ ] Intégration réelle avec SNCF Connect API
- [ ] Configuration réelle des certificats Apple Wallet
- [ ] Configuration réelle des credentials Google Wallet
- [ ] Background job pour expiration automatique des bookings
- [ ] Event Bus réel (RabbitMQ/Azure Service Bus)
- [ ] Monitoring et métriques (Prometheus/Grafana)
- [ ] Tests unitaires et d'intégration
- [ ] Rate limiting
- [ ] Idempotence des endpoints (prevent double booking)

## Licence

Propriétaire - Trip Platform
