# Payment Service

Microservice de gestion des paiements avec intégration Stripe complète.

## Fonctionnalités

- **Création de Payment Intent** - Initialisation de paiements sécurisés via Stripe
- **Confirmation de paiement** - Traitement et confirmation des paiements
- **Remboursements** - Gestion des remboursements totaux ou partiels
- **Annulation de paiement** - Annulation de paiements en attente
- **Webhooks Stripe** - Traitement asynchrone des événements Stripe avec validation de signature
- **Support multi-méthodes** - Cartes bancaires, Apple Pay, Google Pay, SEPA, PayPal, etc.
- **Idempotence** - Prévention des paiements en double via clés d'idempotence
- **Retry avec backoff** - Retry automatique des appels API Stripe
- **Conformité PCI-DSS** - Aucune donnée de carte stockée, utilisation de Stripe Elements

## Architecture

### Clean Architecture (DDD)

```
PaymentService/
├── PaymentService.API/          # Couche présentation (Controllers, Program.cs)
├── PaymentService.Application/  # Couche application (Commands, Queries, Handlers, DTOs)
├── PaymentService.Domain/       # Couche domaine (Entities, ValueObjects, Events)
└── PaymentService.Infrastructure/ # Couche infrastructure (Persistence, Stripe, EventBus)
```

### Entités principales

- **Payment** (Aggregate Root) - Gère le cycle de vie complet du paiement
- **PaymentIntent** - Représente l'intention de paiement Stripe
- **Refund** - Représente un remboursement

### Value Objects

- **Money** - Montant + devise avec opérations sécurisées
- **PaymentStatus** - Statuts du paiement (Pending, Processing, Succeeded, Failed, etc.)
- **PaymentMethod** - Méthodes de paiement supportées

## Configuration

### Variables d'environnement

```bash
# Stripe API Keys (À STOCKER DANS UN VAULT SÉCURISÉ)
STRIPE_SECRET_KEY=sk_test_...
STRIPE_PUBLISHABLE_KEY=pk_test_...
STRIPE_WEBHOOK_SECRET=whsec_...

# Database
ConnectionStrings__PaymentDatabase="Server=sqlserver;Database=PaymentServiceDb;..."

# RabbitMQ
RabbitMQ__Host=rabbitmq
RabbitMQ__Port=5672
```

### Stripe Configuration

1. **Créer un compte Stripe** : https://dashboard.stripe.com/register
2. **Obtenir les clés API** : Dashboard > Developers > API keys
3. **Configurer webhook** : Dashboard > Developers > Webhooks
   - URL: `https://your-domain/api/webhooks/stripe`
   - Événements à souscrire :
     - `payment_intent.succeeded`
     - `payment_intent.payment_failed`
     - `payment_intent.canceled`
     - `charge.succeeded`
     - `charge.refunded`

## Endpoints API

### Payments

```http
POST   /api/payments/intents        # Créer un payment intent
POST   /api/payments/confirm         # Confirmer un paiement
POST   /api/payments/refund          # Rembourser un paiement
GET    /api/payments/{id}            # Récupérer un paiement
GET    /api/payments/booking/{id}   # Récupérer paiement par booking
POST   /api/payments/{id}/cancel    # Annuler un paiement
```

### Webhooks

```http
POST   /api/webhooks/stripe          # Webhook Stripe (événements asynchrones)
GET    /api/webhooks/stripe/health   # Health check webhook
```

## Exemples d'utilisation

### Créer un Payment Intent

```json
POST /api/payments/intents
{
  "bookingId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 150.00,
  "currency": "EUR",
  "paymentMethod": "Card",
  "metadata": {
    "bookingType": "transportation",
    "routeId": "route123"
  }
}
```

**Réponse:**
```json
{
  "id": "...",
  "stripePaymentIntentId": "pi_...",
  "clientSecret": "pi_..._secret_...",
  "amount": 150.00,
  "currency": "EUR",
  "status": "Pending"
}
```

### Confirmer un paiement

```json
POST /api/payments/confirm
{
  "paymentIntentId": "pi_..."
}
```

### Rembourser un paiement

```json
POST /api/payments/refund
{
  "paymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 50.00,
  "reason": "RequestedByCustomer",
  "notes": "Customer requested partial refund"
}
```

## Sécurité et Conformité PCI-DSS

### Principes de sécurité

1. **JAMAIS stocker les numéros de carte** - Utiliser Stripe Elements
2. **JAMAIS stocker les CVV** - Stripe gère la collecte
3. **Validation des webhooks** - Signature Stripe obligatoire
4. **HTTPS obligatoire** - TLS 1.2+ requis
5. **Logging sécurisé** - Masquage des données sensibles
6. **Clés API en vault** - Azure Key Vault / AWS Secrets Manager

### SAQ A-EP Compliance

En utilisant Stripe Elements/Stripe.js, ce service qualifie pour **SAQ A-EP** qui a des exigences PCI-DSS minimales car:

- Stripe collecte et stocke les données de carte
- Notre backend ne voit jamais les données de carte brutes
- Seuls les tokens de paiement sont transmis
- Stripe est certifié PCI DSS Level 1

## Intégration avec autres services

### Events publiés (Integration Events)

- **PaymentCompletedIntegrationEvent** - Paiement réussi (→ Booking Service)
- **PaymentFailedIntegrationEvent** - Paiement échoué (→ Booking Service)

### Events souscrits

- **BookingCreatedIntegrationEvent** - Nouvelle réservation (← Booking Service)

## Tests

### Cartes de test Stripe

```
Succès:          4242 4242 4242 4242
Décliné:         4000 0000 0000 0002
3D Secure:       4000 0025 0000 3155
Fonds insuffis:  4000 0000 0000 9995
```

CVV: N'importe quel 3 chiffres
Date expiration: N'importe quelle date future

## Développement

### Prérequis

- .NET 8.0 SDK
- SQL Server (ou PostgreSQL)
- RabbitMQ
- Compte Stripe (mode test)

### Lancer localement

```bash
cd src/Services/PaymentService/PaymentService.API
dotnet restore
dotnet run
```

### Migrations EF Core

```bash
# Créer une migration
dotnet ef migrations add InitialCreate -p PaymentService.Infrastructure -s PaymentService.API

# Appliquer les migrations
dotnet ef database update -p PaymentService.Infrastructure -s PaymentService.API
```

## Docker

### Build

```bash
docker build -t payment-service:latest -f Dockerfile ../../..
```

### Run

```bash
docker run -p 8080:8080 \
  -e STRIPE_SECRET_KEY=sk_test_... \
  -e STRIPE_WEBHOOK_SECRET=whsec_... \
  payment-service:latest
```

## Monitoring

### Logs

Les logs sont écrits dans `/app/logs/` avec rotation quotidienne.

### Métriques importantes

- Taux de succès des paiements
- Temps de réponse Stripe API
- Nombre de webhooks traités
- Taux d'erreurs de validation

### Health Checks

```http
GET /health
```

## Support

Pour toute question concernant Stripe:
- Documentation: https://stripe.com/docs
- Support: https://support.stripe.com

## Licence

Propriétaire - Tous droits réservés
