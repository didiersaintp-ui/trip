# ADR-0002 : Communication Inter-Services

## Statut
Accepté

## Contexte
Dans une architecture microservices, nous devons définir comment les services communiquent entre eux. Les patterns possibles sont :
- Communication synchrone (REST, gRPC)
- Communication asynchrone (Message queues, Event-driven)
- Hybride

## Décision

Nous adoptons une **approche hybride** :

### Communication Synchrone (REST)
Utilisée pour :
- Les requêtes de type query (lecture) nécessitant une réponse immédiate
- Les API publiques exposées aux clients (mobile, web)
- Les opérations idempotentes et stateless

**Technologies :**
- REST/JSON avec OpenAPI 3.0 pour la documentation
- HTTP/2 pour les performances
- Polly pour la résilience (retry, circuit breaker, timeout)

### Communication Asynchrone (Event-Driven)
Utilisée pour :
- Les commandes (write operations) qui peuvent être traitées de manière asynchrone
- La propagation d'événements entre domaines (Domain Events)
- Les workflows longs (saga pattern)
- La réplication de données (CQRS/Event Sourcing partiel)

**Technologies :**
- RabbitMQ comme message broker
- Pattern Publish/Subscribe pour les événements de domaine
- Pattern Work Queue pour les tâches asynchrones
- Dead Letter Queues pour la gestion des erreurs

### Schéma de Communication

```
Client Mobile/Web
    ↓ (REST/HTTP)
API Gateway
    ↓ (REST)
Services (User, Routing, etc.)
    ↓ (Events/RabbitMQ)
Event Bus
    ↓
Services subscribers
```

## Conséquences

### Positives
- **Découplage** : Les services peuvent évoluer indépendamment
- **Scalabilité** : Les événements asynchrones permettent de gérer les pics de charge
- **Résilience** : Si un service est down, les messages sont mis en queue
- **Traçabilité** : Chaque événement peut être tracé via OpenTelemetry

### Négatives
- **Complexité** : Nécessité de gérer la cohérence éventuelle (eventual consistency)
- **Debugging** : Plus difficile de tracer les flux asynchrones
- **Duplication** : Potentiellement de la duplication de données entre services

## Patterns Implémentés

1. **Request/Response (Synchrone)** : Pour les lectures et les opérations simples
2. **Publish/Subscribe** : Pour les événements de domaine
3. **Outbox Pattern** : Pour garantir la cohérence entre la base de données et les messages
4. **Saga Pattern** : Pour les transactions distribuées (ex: réservation + paiement)

## Exemples

### Synchrone
```
GET /api/routing/itineraries?from=...&to=...
→ Réponse immédiate avec les itinéraires
```

### Asynchrone
```
POST /api/bookings
→ 202 Accepted
→ Event "BookingCreated" publié sur RabbitMQ
→ Payment-Service souscrit à "BookingCreated"
→ Payment-Service traite le paiement
→ Event "PaymentCompleted" ou "PaymentFailed" publié
→ Booking-Service met à jour le statut
```

## Références
- [Enterprise Integration Patterns](https://www.enterpriseintegrationpatterns.com/)
- [Microservices Patterns (Chris Richardson)](https://microservices.io/patterns/index.html)
