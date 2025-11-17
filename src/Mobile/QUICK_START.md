# Quick Start Guide - MaaS Mobile

## Prerequisites Check

Before starting, ensure you have:

- [ ] Node.js 18+ installed (`node --version`)
- [ ] npm or yarn installed
- [ ] React Native development environment set up
- [ ] For iOS: Xcode 14+ with Command Line Tools
- [ ] For Android: Android Studio with SDK
- [ ] For iOS: CocoaPods installed (`sudo gem install cocoapods`)

## Setup in 5 Minutes

### 1. Install Dependencies (2 min)

```bash
# Navigate to project directory
cd src/Mobile

# Install npm packages
npm install

# iOS only - Install CocoaPods
cd ios && pod install && cd ..
```

### 2. Configure Environment (1 min)

```bash
# Copy environment template
cp .env.example .env

# Edit .env with your API keys
# You need at least:
# - API_BASE_URL
# - STRIPE_PUBLISHABLE_KEY (for payments)
# - GOOGLE_MAPS_API_KEY or MAPLIBRE_API_KEY (for maps)
```

### 3. Run the App (2 min)

```bash
# Start Metro bundler
npm start

# In another terminal, run on your preferred platform:

# iOS (Simulator)
npm run ios

# iOS (Specific device)
npm run ios -- --device "iPhone 14 Pro"

# Android (Emulator)
npm run android

# Android (Physical device)
npm run android -- --deviceId=<device-id>
```

## First-Time Setup Checklist

### iOS Development

1. **Install Xcode**
   ```bash
   # Verify installation
   xcode-select --print-path

   # If not installed
   xcode-select --install
   ```

2. **Install CocoaPods**
   ```bash
   sudo gem install cocoapods

   # Install pods
   cd ios && pod install && cd ..
   ```

3. **Configure Signing**
   - Open `ios/MaaS.xcworkspace` in Xcode
   - Select your team in Signing & Capabilities
   - Select a development device or simulator

### Android Development

1. **Install Android Studio**
   - Download from [developer.android.com](https://developer.android.com/studio)
   - Install Android SDK (API 33 recommended)

2. **Configure Environment Variables**
   ```bash
   # Add to ~/.bash_profile or ~/.zshrc
   export ANDROID_HOME=$HOME/Library/Android/sdk
   export PATH=$PATH:$ANDROID_HOME/emulator
   export PATH=$PATH:$ANDROID_HOME/tools
   export PATH=$PATH:$ANDROID_HOME/tools/bin
   export PATH=$PATH:$ANDROID_HOME/platform-tools
   ```

3. **Create Virtual Device**
   - Open Android Studio
   - Tools → Device Manager
   - Create a new device (Pixel 5 recommended)

## Common Issues & Solutions

### Metro Bundler Issues

```bash
# Clear Metro cache
npm start -- --reset-cache

# Or
npx react-native start --reset-cache
```

### iOS Build Fails

```bash
# Clean build folder
cd ios
xcodebuild clean
rm -rf build/
pod install
cd ..
```

### Android Build Fails

```bash
# Clean Gradle
cd android
./gradlew clean
cd ..

# Clear Gradle cache
rm -rf ~/.gradle/caches/
```

### Module Not Found

```bash
# Reinstall dependencies
rm -rf node_modules
npm install

# iOS - Reinstall pods
cd ios
pod deintegrate
pod install
cd ..
```

## Development Workflow

### 1. Run on Physical Device

**iOS:**
```bash
# Connect iPhone via USB
# Trust computer on device
npm run ios -- --device
```

**Android:**
```bash
# Enable USB debugging on device
# Connect via USB
adb devices  # Verify device is connected
npm run android
```

### 2. Hot Reloading

- Shake device or press `Cmd + D` (iOS) / `Cmd + M` (Android)
- Select "Enable Fast Refresh"
- Changes will reload automatically

### 3. Debug Menu

**iOS Simulator:**
- Press `Cmd + D`

**Android Emulator:**
- Press `Cmd + M`

**Physical Device:**
- Shake the device

### 4. Debugging

```bash
# React Native debugger
npm install -g react-devtools
react-devtools

# View logs
# iOS
npx react-native log-ios

# Android
npx react-native log-android
```

## Testing Your Setup

### Run Tests

```bash
# Unit tests
npm test

# Watch mode
npm run test:watch

# Coverage
npm run test:coverage
```

### Check Type Safety

```bash
npm run type-check
```

### Lint Code

```bash
npm run lint
```

## API Configuration

The app expects a backend API with the following endpoints:

```typescript
POST   /auth/login              // Login
POST   /auth/register           // Register
POST   /auth/refresh            // Refresh token
POST   /routing/search          // Search itineraries
POST   /bookings                // Create booking
GET    /bookings                // List bookings
GET    /user/profile            // Get user profile
```

### Mock API for Testing

If you don't have a backend yet, you can:

1. Use [json-server](https://github.com/typicode/json-server)
2. Use [MSW](https://mswjs.io/) for mocking
3. Modify the API services to return mock data

Example mock in `src/services/api/routing.api.ts`:

```typescript
export const routingApi = {
  searchItineraries: async (params: ItinerarySearchParams): Promise<Itinerary[]> => {
    // Mock data for testing
    return [
      {
        id: '1',
        origin: params.origin,
        destination: params.destination,
        duration: 1800,
        price: {amount: 5.50, currency: 'EUR'},
        // ... more mock data
      }
    ];
  },
};
```

## Key Credentials Needed

### Required for Full Functionality

1. **Stripe** (Payment)
   - Get from: https://dashboard.stripe.com/test/apikeys
   - Add to `.env`: `STRIPE_PUBLISHABLE_KEY`

2. **Google Maps** or **MapLibre** (Maps)
   - Google: https://console.cloud.google.com/
   - MapLibre: https://maplibre.org/
   - Add to `.env`: `GOOGLE_MAPS_API_KEY` or `MAPLIBRE_API_KEY`

3. **Firebase** (Push Notifications)
   - Get from: https://console.firebase.google.com/
   - Download `google-services.json` (Android) and `GoogleService-Info.plist` (iOS)
   - Add Firebase config to `.env`

### Optional for Development

- Backend API URL (`API_BASE_URL`)
- Analytics keys (if enabled)

## Next Steps

1. **Explore the Code**
   - Start with `src/App.tsx`
   - Check out the navigation in `src/navigation/`
   - Look at screens in `src/screens/`

2. **Make Your First Change**
   - Edit `src/screens/home/HomeScreen.tsx`
   - Save and see hot reload in action

3. **Add a Feature**
   - Create a new screen
   - Add to navigation
   - Connect to Redux store

4. **Read the Docs**
   - [React Native Docs](https://reactnative.dev/)
   - [React Navigation](https://reactnavigation.org/)
   - [Redux Toolkit](https://redux-toolkit.js.org/)

## Getting Help

- Check `README.md` for detailed documentation
- See `PROJECT_STRUCTURE.md` for architecture overview
- Review TypeScript types in `src/types/`
- Look at existing components for examples

## Production Build

### iOS

```bash
# Archive for App Store
cd ios
xcodebuild archive \
  -workspace MaaS.xcworkspace \
  -scheme MaaS \
  -configuration Release \
  -archivePath build/MaaS.xcarchive
```

### Android

```bash
# Build APK
cd android
./gradlew assembleRelease

# Build AAB (for Play Store)
./gradlew bundleRelease
```

---

Happy coding! 🚀
