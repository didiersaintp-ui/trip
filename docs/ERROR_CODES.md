# Catalogue des Codes d'Erreur - Plateforme Trip MaaS

Ce document catalogue tous les codes d'erreur utilisés dans la plateforme Trip MaaS, leur signification, leurs causes et les solutions recommandées.

## Format des Réponses d'Erreur

Toutes les erreurs suivent le format RFC 7807 (Problem Details for HTTP APIs):

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred",
  "instance": "/api/bookings",
  "traceId": "00-abc123def456...",
  "code": "VALIDATION_ERROR",
  "errors": {
    "field": ["message1", "message2"]
  }
}
```

## Codes d'Erreur Globaux

### DOMAIN_ERROR
- **Type**: Erreur métier générique
- **Status HTTP**: 400 Bad Request
- **Cause**: Violation d'une règle métier
- **Solution**: Vérifier les données envoyées et respecter les règles métier
- **Exemple**:
  ```json
  {
    "code": "DOMAIN_ERROR",
    "title": "Domain Error",
    "detail": "Cannot perform this operation in the current state"
  }
  ```

### VALIDATION_ERROR
- **Type**: Erreur de validation
- **Status HTTP**: 400 Bad Request
- **Cause**: Les données envoyées ne respectent pas les règles de validation
- **Solution**: Vérifier le format et la validité de toutes les données
- **Exemple**:
  ```json
  {
    "code": "VALIDATION_ERROR",
    "title": "Validation Error",
    "errors": {
      "email": ["Invalid email format"],
      "age": ["Age must be between 0 and 120"]
    }
  }
  ```

### NOT_FOUND
- **Type**: Ressource non trouvée
- **Status HTTP**: 404 Not Found
- **Cause**: La ressource demandée n'existe pas ou a été supprimée
- **Solution**: Vérifier l'identifiant de la ressource
- **Exemple**:
  ```json
  {
    "code": "NOT_FOUND",
    "title": "Resource Not Found",
    "detail": "Booking with identifier '12345' was not found",
    "entityName": "Booking",
    "entityId": "12345"
  }
  ```

### CONFLICT
- **Type**: Conflit de ressource
- **Status HTTP**: 409 Conflict
- **Cause**: La ressource existe déjà ou est dans un état incompatible
- **Solution**: Vérifier l'état de la ressource ou utiliser une autre valeur unique
- **Exemple**:
  ```json
  {
    "code": "CONFLICT",
    "title": "Conflict",
    "detail": "User with email 'user@example.com' already exists"
  }
  ```

### UNAUTHORIZED
- **Type**: Non autorisé
- **Status HTTP**: 401 Unauthorized
- **Cause**: Authentification requise ou invalide
- **Solution**: Fournir des credentials valides
- **Exemple**:
  ```json
  {
    "code": "UNAUTHORIZED",
    "title": "Unauthorized",
    "detail": "Authentication token is missing or invalid"
  }
  ```

### BUSINESS_RULE_VIOLATION
- **Type**: Violation de règle métier
- **Status HTTP**: 400 Bad Request
- **Cause**: L'opération viole une règle métier spécifique
- **Solution**: Respecter la règle métier indiquée
- **Exemple**:
  ```json
  {
    "code": "BUSINESS_RULE_VIOLATION",
    "title": "Business Rule Violation",
    "detail": "Cannot cancel booking less than 24 hours before departure"
  }
  ```

## Codes d'Erreur Spécifiques aux Services

### BookingService

#### BOOKING_001: BOOKING_NOT_MODIFIABLE
- **Cause**: La réservation ne peut plus être modifiée (déjà confirmée, annulée, ou expirée)
- **Solution**: Vérifier l'état de la réservation avant modification
- **HTTP Status**: 409 Conflict

#### BOOKING_002: INVALID_PASSENGER_COUNT
- **Cause**: Nombre de passagers invalide (0 ou > 9)
- **Solution**: Spécifier entre 1 et 9 passagers
- **HTTP Status**: 400 Bad Request

#### BOOKING_003: INVALID_TRIP_DATES
- **Cause**: Dates de voyage incohérentes (départ après arrivée, dans le passé)
- **Solution**: Vérifier que departure_time < arrival_time et dans le futur
- **HTTP Status**: 400 Bad Request

#### BOOKING_004: PAYMENT_REQUIRED
- **Cause**: Paiement nécessaire pour confirmer la réservation
- **Solution**: Effectuer le paiement avant confirmation
- **HTTP Status**: 402 Payment Required

### RoutingService

#### ROUTING_001: INVALID_COORDINATES
- **Cause**: Coordonnées GPS invalides (hors limites -90/90, -180/180)
- **Solution**: Vérifier les coordonnées GPS
- **HTTP Status**: 400 Bad Request

#### ROUTING_002: SAME_ORIGIN_DESTINATION
- **Cause**: Origine et destination identiques
- **Solution**: Spécifier des points différents
- **HTTP Status**: 400 Bad Request

#### ROUTING_003: NO_ROUTE_FOUND
- **Cause**: Aucun itinéraire trouvé avec les critères spécifiés
- **Solution**: Assouplir les critères ou vérifier la connectivité
- **HTTP Status**: 404 Not Found

#### ROUTING_004: INVALID_TRANSPORT_MODE
- **Cause**: Mode de transport non supporté
- **Solution**: Utiliser l'un des modes: walk, bike, bus, train, metro, tram, car
- **HTTP Status**: 400 Bad Request

#### ROUTING_005: ROUTE_TOO_LONG
- **Cause**: Distance entre origine et destination trop grande (> 500 km)
- **Solution**: Utiliser des points intermédiaires ou un autre service
- **HTTP Status**: 400 Bad Request

### GeocodingService

#### GEOCODING_001: INVALID_GPS_COORDINATES
- **Cause**: Coordonnées (0,0) ou hors limites valides
- **Solution**: Vérifier les coordonnées GPS
- **HTTP Status**: 400 Bad Request

#### GEOCODING_002: QUERY_TOO_SHORT
- **Cause**: Requête de recherche trop courte (< 2 caractères)
- **Solution**: Fournir au moins 2 caractères pour la recherche
- **HTTP Status**: 400 Bad Request

#### GEOCODING_003: SEARCH_LIMIT_EXCEEDED
- **Cause**: Limite de résultats demandés trop élevée (> 100)
- **Solution**: Réduire la limite à maximum 100 résultats
- **HTTP Status**: 400 Bad Request

#### GEOCODING_004: BOUNDING_BOX_TOO_LARGE
- **Cause**: Zone de recherche trop grande (> 10° dans chaque direction)
- **Solution**: Réduire la zone de recherche
- **HTTP Status**: 400 Bad Request

### DataIngestor

#### DATA_001: INVALID_GTFS_FEED
- **Cause**: Feed GTFS invalide ou corrompu
- **Solution**: Vérifier l'intégrité du fichier GTFS
- **HTTP Status**: 400 Bad Request

#### DATA_002: MISSING_REQUIRED_FILES
- **Cause**: Fichiers GTFS obligatoires manquants (agency.txt, stops.txt, etc.)
- **Solution**: S'assurer que tous les fichiers requis sont présents
- **HTTP Status**: 400 Bad Request

#### DATA_003: DATA_QUALITY_TOO_LOW
- **Cause**: Score de qualité des données < 60/100
- **Solution**: Corriger les erreurs de données avant import
- **HTTP Status**: 422 Unprocessable Entity

#### DATA_004: DUPLICATE_STOP_IDS
- **Cause**: Identifiants de stops dupliqués dans le feed
- **Solution**: Utiliser des identifiants uniques pour chaque stop
- **HTTP Status**: 400 Bad Request

#### DATA_005: INVALID_COORDINATES
- **Cause**: Coordonnées GPS hors France/DOM-TOM ou invalides
- **Solution**: Vérifier les coordonnées (France: 42°N-51°N, -5°E-10°E)
- **HTTP Status**: 400 Bad Request

#### DATA_006: INCOHERENT_TIMES
- **Cause**: Horaires incohérents (arrival > departure)
- **Solution**: Vérifier que arrival_time <= departure_time
- **HTTP Status**: 400 Bad Request

### RealtimeService

#### REALTIME_001: VEHICLE_POSITION_ANOMALY
- **Cause**: Position GPS du véhicule aberrante (vitesse > 500 km/h)
- **Solution**: Vérifier les données de position
- **HTTP Status**: 422 Unprocessable Entity

#### REALTIME_002: EXCESSIVE_DELAY
- **Cause**: Retard anormalement élevé (> 6 heures)
- **Solution**: Vérifier les données de retard
- **HTTP Status**: 422 Unprocessable Entity

#### REALTIME_003: STALE_DATA
- **Cause**: Données temps réel trop anciennes (> 5 minutes)
- **Solution**: Attendre une mise à jour récente
- **HTTP Status**: 410 Gone

### PaymentService

#### PAYMENT_001: INVALID_AMOUNT
- **Cause**: Montant invalide (négatif ou > 1000€)
- **Solution**: Vérifier le montant du paiement
- **HTTP Status**: 400 Bad Request

#### PAYMENT_002: PAYMENT_FAILED
- **Cause**: Échec du paiement (carte refusée, fonds insuffisants, etc.)
- **Solution**: Vérifier les informations de paiement
- **HTTP Status**: 402 Payment Required

#### PAYMENT_003: PAYMENT_ALREADY_PROCESSED
- **Cause**: Paiement déjà traité (double soumission)
- **Solution**: Ne pas soumettre le même paiement plusieurs fois
- **HTTP Status**: 409 Conflict

### UserService

#### USER_001: INVALID_EMAIL
- **Cause**: Format d'email invalide
- **Solution**: Utiliser un format email valide
- **HTTP Status**: 400 Bad Request

#### USER_002: EMAIL_ALREADY_EXISTS
- **Cause**: Un utilisateur avec cet email existe déjà
- **Solution**: Utiliser un autre email ou se connecter
- **HTTP Status**: 409 Conflict

#### USER_003: WEAK_PASSWORD
- **Cause**: Mot de passe trop faible
- **Solution**: Utiliser au moins 8 caractères avec majuscules, minuscules et chiffres
- **HTTP Status**: 400 Bad Request

#### USER_004: INVALID_DATE_OF_BIRTH
- **Cause**: Date de naissance dans le futur
- **Solution**: Fournir une date de naissance valide
- **HTTP Status**: 400 Bad Request

## Codes d'Erreur Réseau

### NETWORK_001: REQUEST_TIMEOUT
- **Cause**: La requête a expiré (timeout > 30s)
- **Solution**: Réessayer ou vérifier la connectivité réseau
- **HTTP Status**: 408 Request Timeout

### NETWORK_002: CIRCUIT_BREAKER_OPEN
- **Cause**: Circuit breaker ouvert après échecs répétés
- **Solution**: Attendre 60 secondes avant de réessayer
- **HTTP Status**: 503 Service Unavailable

### NETWORK_003: RATE_LIMIT_EXCEEDED
- **Cause**: Trop de requêtes en peu de temps
- **Solution**: Respecter le header Retry-After
- **HTTP Status**: 429 Too Many Requests

### NETWORK_004: SERVICE_UNAVAILABLE
- **Cause**: Service temporairement indisponible
- **Solution**: Réessayer plus tard
- **HTTP Status**: 503 Service Unavailable

## Codes d'Erreur de Qualité de Données

### DQ_001: STATISTICAL_ANOMALY
- **Cause**: Valeur détectée comme anomalie statistique (> 3 écarts-types)
- **Solution**: Vérifier la valeur ou ajuster les seuils
- **Severity**: Medium

### DQ_002: OUT_OF_RANGE
- **Cause**: Valeur hors de la plage autorisée
- **Solution**: Ajuster la valeur pour qu'elle soit dans la plage valide
- **Severity**: High

### DQ_003: PHYSICALLY_IMPOSSIBLE
- **Cause**: Données physiquement impossibles (ex: vitesse > 500 km/h)
- **Solution**: Corriger les données
- **Severity**: Critical

### DQ_004: DUPLICATE_DATA
- **Cause**: Données dupliquées détectées
- **Solution**: Utiliser des identifiants uniques
- **Severity**: High

## Logging et Traçabilité

Chaque erreur est loggée avec:
- **TraceId**: Identifiant unique de la requête (pour traçabilité distribuée)
- **Timestamp**: Horodatage UTC
- **UserId**: Identifiant utilisateur (si authentifié)
- **ServiceName**: Nom du service source
- **Environment**: Environnement (Development, Staging, Production)

Exemple de log:
```
[2025-11-17 10:30:45 UTC] [ERROR] [BookingService] [TraceId: 00-abc123def456] [UserId: user@example.com]
ValidationException: One or more validation errors occurred
Fields: {
  "departureTime": ["Departure time must be in the future"]
}
```

## Métriques des Erreurs

Les métriques suivantes sont collectées pour chaque type d'erreur:
- Fréquence (erreurs/minute)
- Taux d'erreur par endpoint
- Distribution par code d'erreur
- Temps de réponse moyen en cas d'erreur

Dashboards disponibles dans Grafana pour le monitoring.

## Contact et Support

Pour toute question sur les codes d'erreur:
- Documentation API: https://api.trip.fr/docs
- Support technique: support@trip.fr
- Slack: #trip-dev-support
