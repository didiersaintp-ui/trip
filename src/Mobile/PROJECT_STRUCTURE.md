# MaaS Mobile - Project Structure

## Complete File Tree

```
src/Mobile/
├── __tests__/                          # Test files
│   ├── components/
│   │   └── Button.test.tsx            # Button component tests
│   └── setup.ts                       # Jest setup
│
├── src/
│   ├── components/                    # UI Components
│   │   ├── booking/
│   │   │   ├── PassengerPicker.tsx   # Passenger selection component
│   │   │   ├── QRCodeDisplay.tsx     # QR code display for tickets
│   │   │   └── index.ts
│   │   ├── itinerary/
│   │   │   ├── LegItem.tsx           # Single leg display
│   │   │   └── index.ts
│   │   ├── map/
│   │   │   ├── MapView.tsx           # Map component wrapper
│   │   │   └── index.ts
│   │   ├── payment/
│   │   │   ├── CardInput.tsx         # Credit card input
│   │   │   └── index.ts
│   │   ├── theme/
│   │   │   ├── theme.ts              # Theme configuration
│   │   │   └── ThemeProvider.tsx     # Theme context provider
│   │   └── ui/
│   │       ├── Badge.tsx             # Badge component
│   │       ├── Button.tsx            # Button component
│   │       ├── Card.tsx              # Card component
│   │       ├── Text.tsx              # Text component
│   │       ├── TextInput.tsx         # Text input component
│   │       └── index.ts
│   │
│   ├── config/                        # Configuration files
│   │   ├── api.config.ts             # API endpoints configuration
│   │   ├── env.ts                    # Environment variables
│   │   ├── map.config.ts             # Map configuration
│   │   └── index.ts
│   │
│   ├── features/                      # Feature modules
│   │   ├── notifications/
│   │   │   └── NotificationService.ts # Push notification service
│   │   └── offline/
│   │       └── OfflineService.ts     # Offline mode service
│   │
│   ├── hooks/                         # Custom React hooks
│   │
│   ├── navigation/                    # Navigation configuration
│   │   ├── AuthNavigator.tsx         # Auth flow navigator
│   │   ├── HomeNavigator.tsx         # Home stack navigator
│   │   ├── MainNavigator.tsx         # Main tab navigator
│   │   ├── ProfileNavigator.tsx      # Profile stack navigator
│   │   ├── RootNavigator.tsx         # Root navigator
│   │   └── index.ts
│   │
│   ├── screens/                       # Screen components
│   │   ├── auth/
│   │   │   ├── ForgotPasswordScreen.tsx
│   │   │   ├── LoginScreen.tsx
│   │   │   └── RegisterScreen.tsx
│   │   ├── booking/
│   │   │   ├── BookingConfirmationScreen.tsx
│   │   │   ├── BookingScreen.tsx
│   │   │   ├── BookingsScreen.tsx
│   │   │   └── PaymentScreen.tsx
│   │   ├── home/
│   │   │   ├── HomeScreen.tsx
│   │   │   ├── ItineraryDetailScreen.tsx
│   │   │   └── ItineraryResultsScreen.tsx
│   │   ├── onboarding/
│   │   │   ├── OnboardingScreen.tsx
│   │   │   └── SplashScreen.tsx
│   │   ├── profile/
│   │   │   ├── EditProfileScreen.tsx
│   │   │   ├── FavoritesScreen.tsx
│   │   │   ├── HistoryScreen.tsx
│   │   │   ├── NotificationsScreen.tsx
│   │   │   ├── PaymentMethodsScreen.tsx
│   │   │   ├── ProfileScreen.tsx
│   │   │   └── SettingsScreen.tsx
│   │   └── search/
│   │       ├── SearchLocationScreen.tsx
│   │       └── SearchScreen.tsx
│   │
│   ├── services/                      # External services
│   │   ├── api/
│   │   │   ├── auth.api.ts           # Authentication API
│   │   │   ├── booking.api.ts        # Booking API
│   │   │   ├── client.ts             # API client with interceptors
│   │   │   ├── routing.api.ts        # Routing API
│   │   │   └── user.api.ts           # User API
│   │   └── storage/
│   │       ├── asyncStorage.ts       # AsyncStorage wrapper
│   │       ├── authStorage.ts        # Secure storage for auth tokens
│   │       └── index.ts
│   │
│   ├── store/                         # Redux store
│   │   ├── slices/
│   │   │   ├── authSlice.ts          # Auth state slice
│   │   │   ├── bookingsSlice.ts      # Bookings state slice
│   │   │   └── itinerariesSlice.ts   # Itineraries state slice
│   │   ├── hooks.ts                  # Redux typed hooks
│   │   └── index.ts                  # Store configuration
│   │
│   ├── types/                         # TypeScript types
│   │   ├── auth.types.ts             # Authentication types
│   │   ├── booking.types.ts          # Booking types
│   │   ├── itinerary.types.ts        # Itinerary types
│   │   ├── location.types.ts         # Location types
│   │   ├── navigation.types.ts       # Navigation types
│   │   ├── notification.types.ts     # Notification types
│   │   ├── payment.types.ts          # Payment types
│   │   ├── transport.types.ts        # Transport types
│   │   ├── user.types.ts             # User types
│   │   └── index.ts
│   │
│   ├── utils/                         # Utility functions
│   │   ├── constants.ts              # App constants
│   │   ├── formatters.ts             # Formatting utilities
│   │   ├── helpers.ts                # Helper functions
│   │   ├── validators.ts             # Validation utilities
│   │   └── index.ts
│   │
│   └── App.tsx                        # Main app component
│
├── .env.example                       # Environment variables example
├── .eslintrc.js                       # ESLint configuration
├── .gitignore                         # Git ignore rules
├── .prettierrc.js                     # Prettier configuration
├── .watchmanconfig                    # Watchman configuration
├── app.json                           # App configuration
├── babel.config.js                    # Babel configuration
├── index.js                           # App entry point
├── metro.config.js                    # Metro bundler configuration
├── package.json                       # NPM dependencies
├── README.md                          # Project documentation
├── tsconfig.json                      # TypeScript configuration
└── PROJECT_STRUCTURE.md              # This file
```

## Key Features Implemented

### 1. Authentication Flow
- Login screen with form validation
- Registration screen
- Forgot password flow
- JWT token management with auto-refresh
- Secure token storage using Keychain

### 2. Navigation
- Stack navigation for hierarchical flows
- Tab navigation for main sections
- Modal presentations for search and forms
- Type-safe navigation with TypeScript

### 3. Itinerary Search & Booking
- Location search with autocomplete
- Multimodal route planning
- Itinerary comparison
- Passenger selection
- Booking flow
- Payment integration with Stripe
- QR code ticket generation

### 4. User Profile
- Profile management
- Favorite locations
- Trip history
- Payment methods
- App settings
- Notifications preferences

### 5. UI Components
- Complete design system
- Light/dark theme support
- Accessible components
- Reusable component library

### 6. State Management
- Redux Toolkit for global state
- Redux persist for offline support
- Type-safe actions and selectors

### 7. API Integration
- Axios client with interceptors
- Automatic token refresh
- Error handling
- Type-safe API calls

### 8. Features
- Push notifications (FCM)
- Offline mode with caching
- Real-time updates
- Map integration

## Technology Decisions

### Why Redux Toolkit?
- Simplified Redux setup
- Built-in best practices
- Excellent TypeScript support
- RTK Query for API calls

### Why React Navigation?
- Industry standard
- Great TypeScript support
- Flexible and customizable
- Active community

### Why Formik + Yup?
- Simplified form handling
- Built-in validation
- Good React Native support

### Why Stripe?
- Secure payment processing
- Excellent SDK
- PCI compliance

## Next Steps

1. **Complete API Integration**
   - Connect to actual backend APIs
   - Implement real-time updates via WebSocket
   - Add proper error handling

2. **Enhanced Features**
   - Apple Wallet / Google Wallet integration
   - Advanced route filtering
   - Accessibility improvements
   - Multi-language support (i18n)

3. **Performance Optimization**
   - Image optimization
   - Code splitting
   - Bundle size optimization
   - Memory leak fixes

4. **Testing**
   - Increase test coverage
   - Add E2E tests with Detox
   - Integration tests
   - Snapshot tests

5. **CI/CD**
   - Set up GitHub Actions
   - Automated testing
   - Automated builds
   - App distribution

## Development Guidelines

### Code Style
- Follow ESLint rules
- Use Prettier for formatting
- Write TypeScript types for everything
- Use functional components with hooks

### Component Structure
- Keep components small and focused
- Extract reusable logic to hooks
- Use proper prop types
- Add JSDoc comments

### State Management
- Keep state as local as possible
- Use Redux for truly global state
- Avoid prop drilling

### Testing
- Write tests for critical paths
- Test user interactions
- Mock external dependencies
- Aim for >80% coverage

## Useful Commands

```bash
# Development
npm start                  # Start Metro bundler
npm run ios               # Run on iOS
npm run android           # Run on Android

# Testing
npm test                  # Run unit tests
npm run test:watch        # Run tests in watch mode
npm run test:coverage     # Generate coverage report

# Code Quality
npm run lint              # Run ESLint
npm run type-check        # Run TypeScript compiler

# Build
npm run pod-install       # Install iOS dependencies
```
