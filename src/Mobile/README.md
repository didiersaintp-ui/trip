# MaaS Mobile Application

Mobility as a Service (MaaS) - A comprehensive React Native mobile application for multimodal transportation planning and booking.

## Features

- **Multimodal Route Planning**: Search and compare routes across different transport modes (bus, metro, train, bike, walking, etc.)
- **Real-time Information**: Live departure times, delays, and occupancy data
- **Booking & Payment**: In-app ticket booking with Stripe integration
- **Digital Tickets**: QR code-based tickets for easy boarding
- **User Profiles**: Save favorite locations and preferences
- **Push Notifications**: Real-time alerts for delays, platform changes, and promotions
- **Offline Support**: Cached data for offline access
- **Accessibility**: WCAG-compliant UI with support for screen readers
- **Multi-language**: French and English support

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
