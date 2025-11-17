# UserService - Microservice d'Authentification et Gestion des Utilisateurs

## Description

Service d'authentification et de gestion des utilisateurs pour la plateforme de planification de trajets multimodaux. Implémente OAuth2/OpenID Connect via OpenIddict, avec support RGPD complet.

## Architecture

### Clean Architecture / DDD

Le projet est organisé en 4 couches :

1. **UserService.Domain** - Entités, Value Objects, Interfaces
2. **UserService.Application** - Commands, Queries, Handlers (CQRS/MediatR)
3. **UserService.Infrastructure** - Implémentations (EF Core, Repositories, Services)
4. **UserService.API** - Contrôleurs REST, Configuration

## Fonctionnalités

### Authentification
- ✅ Inscription utilisateur avec validation email forte
- ✅ Connexion avec JWT (Access Token + Refresh Token)
- ✅ Rafraîchissement de token
- ✅ Déconnexion (révocation de tokens)
- ✅ Récupération de mot de passe
- ✅ Réinitialisation de mot de passe

### Gestion du Profil
- ✅ Consultation du profil utilisateur
- ✅ Mise à jour du profil
- ✅ Suppression du compte (RGPD)
- ✅ Export des données personnelles (RGPD)

### Préférences Utilisateur
- ✅ Préférences de transport (modes préférés/exclus)
- ✅ Critères d'optimisation (rapide, économique, écologique)
- ✅ Préférences de marche (distance max, vitesse)
- ✅ Préférences de notifications
- ✅ Langue et devise
- ✅ Adresses favorites (domicile, travail, personnalisées)
- ✅ Préférences d'accessibilité (PMR)

## Technologies

- **ASP.NET Core 8.0**
- **Entity Framework Core** - ORM avec PostgreSQL
- **OpenIddict** - OAuth2/OpenID Connect
- **Argon2** - Hashing de mots de passe
- **JWT** - Tokens d'authentification
- **MediatR** - Pattern CQRS
- **FluentValidation** - Validation des données
- **AutoMapper** - Mapping DTO ↔ Entités

## Sécurité

### Password Policy
- Minimum 8 caractères
- Au moins 1 majuscule
- Au moins 1 minuscule
- Au moins 1 chiffre
- Au moins 1 caractère spécial

### Tokens
- **Access Token** : JWT, expiration 15 minutes
- **Refresh Token** : expiration 7 jours, stocké en base avec historique

### Hashing
- **Argon2id** avec paramètres sécurisés :
  - Salt : 128 bits
  - Hash : 256 bits
  - Iterations : 4
  - Memory : 128 MB
  - Parallelism : 2

## RGPD

### Droit à l'oubli
- Soft delete avec anonymisation automatique
- Révocation de tous les tokens
- Conservation de l'audit trail

### Droit à la portabilité
- Export complet des données en JSON
- Inclut profil, préférences, adresses favorites

## API Endpoints

### Authentication
```
POST   /api/auth/register          - Inscription
POST   /api/auth/login             - Connexion
POST   /api/auth/refresh-token     - Rafraîchir le token
POST   /api/auth/logout            - Déconnexion
POST   /api/auth/forgot-password   - Mot de passe oublié
POST   /api/auth/reset-password    - Réinitialiser le mot de passe
```

### Users
```
GET    /api/users/me               - Profil utilisateur
PUT    /api/users/me               - Mettre à jour le profil
DELETE /api/users/me               - Supprimer le compte
GET    /api/users/me/export        - Exporter les données (RGPD)
```

### Preferences
```
GET    /api/users/me/preferences                  - Préférences
PUT    /api/users/me/preferences                  - Mettre à jour préférences
GET    /api/users/me/favorite-addresses           - Adresses favorites
PUT    /api/users/me/favorite-addresses           - Mettre à jour adresses
GET    /api/users/me/accessibility-preferences    - Préférences PMR
PUT    /api/users/me/accessibility-preferences    - Mettre à jour PMR
```

## Configuration

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=userservice_db;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "Secret": "YourSuperSecretKey...",
    "Issuer": "UserService",
    "Audience": "TripPlannerApp",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
```

## Démarrage

### Prérequis
- .NET 8.0 SDK
- PostgreSQL 15+

### Base de données
```bash
cd src/Services/UserService/UserService.API
dotnet ef migrations add InitialCreate --project ../UserService.Infrastructure
dotnet ef database update
```

### Exécution
```bash
cd src/Services/UserService/UserService.API
dotnet run
```

### Docker
```bash
cd src/Services/UserService
docker build -t userservice:latest -f Dockerfile ../../..
docker run -p 5001:80 userservice:latest
```

## Tests

### Exemple de requête
```bash
# Inscription
curl -X POST http://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "user@example.com",
    "password": "Password123!",
    "firstName": "John",
    "lastName": "Doe",
    "dateOfBirth": "1990-01-01"
  }'

# Connexion
curl -X POST http://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "user@example.com",
    "password": "Password123!"
  }'

# Profil (avec token)
curl -X GET http://localhost:5001/api/users/me \
  -H "Authorization: Bearer {access_token}"
```

## Health Check
```
GET /health
```

## Swagger
```
http://localhost:5001/swagger
```

## Audit Trail

Toutes les entités utilisateur incluent :
- `CreatedAt` - Date de création
- `UpdatedAt` - Date de dernière modification
- `LastLoginAt` - Dernière connexion

Les refresh tokens incluent :
- Adresse IP de création
- Adresse IP de révocation
- Raison de révocation
- Token de remplacement
