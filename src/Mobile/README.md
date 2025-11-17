# MaaS Mobile Application

Application mobile React Native **ultra-professionnelle** pour la plateforme MaaS (Mobility as a Service).

**🎯 Qualité production | ✨ UX parfaite | 📴 Offline-first | 🔒 Sécurisé**

## ⭐ Caractéristiques principales

### 🎨 UX & Interface
- **Design moderne et intuitif** avec animations Lottie fluides
- **Mode sombre/clair** automatique ou manuel
- **Internationalisation** complète (FR/EN) avec i18next
- **Accessibilité** optimisée (VoiceOver, TalkBack, contraste élevé)
- **Animations natives** avec Reanimated pour 60 FPS
- **Skeleton screens** pour les états de chargement
- **Error boundaries** pour une gestion d'erreurs élégante
- **Haptic feedback** sur toutes les interactions importantes
- **Pull-to-refresh** sur toutes les listes

### 🗺️ Carte & Recherche
- **Carte interactive MapLibre** avec clustering intelligent des POI
- **Géolocalisation** en temps réel avec permissions handling
- **Autocomplete** avec debounce pour la recherche optimisée
- **Suggestions intelligentes** (lieux fréquents, favoris)
- **Affichage positions véhicules** en temps réel via WebSocket

### 🚌 Itinéraires & Navigation
- **Comparaison visuelle** des itinéraires avec graphiques
- **Affichage temps réel** des retards et perturbations
- **Indicateurs visuels** (CO2, prix, confort, accessibilité PMR)
- **Tri par critère** (prix, durée, émissions, départ)
- **Favoris** avec synchronisation cloud
- **Partage d'itinéraire** via toutes les apps
- **Timeline détaillée** avec icônes modes
- **Carte du trajet** avec tracé polyline
- **Alertes perturbations** en temps réel
- **Info affluence** prévue
- **Guidage pas à pas** en temps réel

### 🧭 Navigation Guidée
- **Instructions pas à pas** avec geofencing
- **Notifications** avant chaque étape
- **Vibration** aux changements importants
- **Alerte de déviation** du trajet
- **Calcul ETA** dynamique
- **Bouton "Signaler un problème"**
- **Instructions vocales** (optionnel)

### 💳 Réservation & Paiement
- **Sélection passagers** avec tarifs dynamiques
- **Gestion des réductions** et codes promo
- **Sélection de siège** (si applicable)
- **Intégration Stripe** complète et sécurisée
- **Apple Pay / Google Pay** support natif
- **Gestion cartes enregistrées** (stockage sécurisé)
- **Validation PCI-DSS**
- **Retry automatique** en cas d'échec
- **QR code** grand format pour l'embarquement
- **Apple Wallet / Google Wallet** intégration

### 🔔 Notifications Intelligentes
- **Rappel 30 min avant départ** configurable
- **Alerte retard** sur la ligne
- **Alerte changement de quai**
- **Suggestion itinéraire alternatif** si perturbation
- **Alerte affluence** élevée
- **Deep linking** vers les écrans pertinents
- **Topics par ligne/arrêt**
- **Silent notifications** pour sync en arrière-plan
- **Badge count** management

### 📴 Mode Offline
- **Cache intelligent** des dernières recherches
- **Itinéraires favoris** disponibles offline
- **Données cartographiques** en cache
- **Horaires fréquents** stockés localement
- **Queue d'actions offline** avec retry automatique
- **Détection réseau** temps réel
- **Indicateur** offline/online dans l'UI
- **Synchronisation** automatique au retour en ligne

### ⭐ Favoris Intelligents
- **Détection automatique** domicile/travail
- **Suggestions selon l'heure** (matin = bureau, soir = domicile)
- **Lieux fréquents** détectés automatiquement
- **Synchronisation cloud**
- **Widgets** (si possible sur la plateforme)

### 📊 Historique & Statistiques
- **Liste complète** des trajets passés
- **Statistiques détaillées** (km, temps, CO2, coût)
- **CO2 économisé** vs. voiture
- **Calories brûlées** (estimation marche)
- **Graphiques mensuels** interactifs
- **Export CSV** complet
- **Modes les plus utilisés**

### ♿ Accessibilité
- **VoiceOver / TalkBack** complet sur tous les éléments
- **Texte agrandissable** avec tailles système
- **Contraste élevé** en option
- **Navigation clavier** complète
- **Hints vocaux** pour actions complexes

## Tech Stack

- **Framework**: React Native 0.73
- **Language**: TypeScript
- **State Management**: Redux Toolkit
- **Navigation**: React Navigation v6
- **UI Library**: React Native Paper + Custom Components
- **Maps**: React Native Maps / MapLibre
- **Forms**: Formik + Yup
- **Payment**: Stripe React Native SDK
- **Push Notifications**: Firebase Cloud Messaging
- **Storage**: AsyncStorage + React Native Keychain
- **Testing**: Jest + React Native Testing Library

## Project Structure

```
src/
├── components/         # Reusable UI components
│   ├── ui/            # Base components (Button, Text, Card, etc.)
│   ├── theme/         # Theme configuration and provider
│   ├── map/           # Map components
│   ├── itinerary/     # Itinerary-specific components
│   ├── booking/       # Booking components
│   └── payment/       # Payment components
├── config/            # App configuration
│   ├── env.ts         # Environment variables
│   ├── api.config.ts  # API endpoints
│   └── map.config.ts  # Map settings
├── features/          # Feature modules
│   ├── notifications/ # Push notifications
│   └── offline/       # Offline mode
├── navigation/        # Navigation configuration
│   ├── RootNavigator.tsx
│   ├── AuthNavigator.tsx
│   ├── MainNavigator.tsx
│   ├── HomeNavigator.tsx
│   └── ProfileNavigator.tsx
├── screens/           # Screen components
│   ├── auth/          # Authentication screens
│   ├── home/          # Home and itinerary screens
│   ├── search/        # Search screens
│   ├── booking/       # Booking screens
│   ├── profile/       # Profile screens
│   └── onboarding/    # Onboarding screens
├── services/          # API and external services
│   ├── api/           # API client and endpoints
│   └── storage/       # Storage services
├── store/             # Redux store
│   ├── slices/        # Redux slices
│   └── hooks.ts       # Redux hooks
├── types/             # TypeScript type definitions
├── utils/             # Utility functions
└── App.tsx            # Main app component
```

## Getting Started

### Prerequisites

- Node.js >= 18
- React Native development environment
- iOS: Xcode 14+
- Android: Android Studio

### Installation

```bash
# Install dependencies
npm install

# iOS only - Install pods
cd ios && pod install && cd ..
```

### Environment Variables

Create a `.env` file in the root directory:

```env
API_BASE_URL=https://api.maas.example.com
MAPLIBRE_API_KEY=your_maplibre_key
GOOGLE_MAPS_API_KEY=your_google_maps_key
STRIPE_PUBLISHABLE_KEY=your_stripe_key
FIREBASE_API_KEY=your_firebase_key
```

### Running the App

```bash
# Start Metro bundler
npm start

# Run on iOS
npm run ios

# Run on Android
npm run android
```

## Development

### Scripts

```bash
# Run tests
npm test

# Run tests in watch mode
npm run test:watch

# Run tests with coverage
npm run test:coverage

# Type checking
npm run type-check

# Linting
npm run lint
```

### Testing

```bash
# Unit tests
npm test

# E2E tests
npm run test:e2e:build
npm run test:e2e
```

## Architecture

### State Management

The app uses Redux Toolkit for state management with the following slices:

- `authSlice`: User authentication and profile
- `itinerariesSlice`: Search results and selected itinerary
- `bookingsSlice`: User bookings and tickets

### Navigation

React Navigation v6 with the following navigators:

- **RootNavigator**: Top-level navigator (Splash, Onboarding, Auth, Main)
- **AuthNavigator**: Authentication flow (Login, Register, Forgot Password)
- **MainNavigator**: Bottom tab navigation (Home, Search, Bookings, Profile)
- **HomeNavigator**: Stack navigator for home and itinerary screens
- **ProfileNavigator**: Stack navigator for profile and settings screens

### API Integration

API client built with Axios includes:

- Request/response interceptors
- Automatic token refresh
- Error handling
- TypeScript types

### Design System

Custom design system with:

- Theme support (light/dark mode)
- Reusable components
- Consistent spacing and colors
- Typography system
- Accessibility features

## Key Dependencies

```json
{
  "@react-navigation/native": "^6.1.9",
  "@reduxjs/toolkit": "^2.0.1",
  "@stripe/stripe-react-native": "^0.35.0",
  "@react-native-firebase/messaging": "^19.0.0",
  "react-native-maps": "^1.10.0",
  "react-native-paper": "^5.12.3",
  "formik": "^2.4.5",
  "yup": "^1.3.3",
  "axios": "^1.6.5"
}
```

## Contributing

1. Create a feature branch
2. Make your changes
3. Add tests
4. Run linting and tests
5. Submit a pull request

## License

Proprietary - All rights reserved

## Support

For issues and questions, contact the development team.
