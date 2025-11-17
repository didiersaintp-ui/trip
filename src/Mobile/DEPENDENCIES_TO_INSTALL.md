# Dépendances à installer

Pour que toutes les nouvelles fonctionnalités fonctionnent, vous devez installer les dépendances supplémentaires suivantes :

## Dépendances NPM

### Géolocalisation
```bash
npm install @react-native-community/geolocation
npm install react-native-permissions
```

### Notifications
```bash
npm install @notifee/react-native
# Firebase déjà installé
```

### Réseau (pour OfflineService)
```bash
npm install @react-native-community/netinfo
```

### Localisation
```bash
npm install react-native-localize
# i18next et react-i18next déjà installés
```

### Lottie (déjà installé)
```bash
# Déjà présent dans package.json
# lottie-react-native: ^6.5.1
```

### Tests (déjà installés)
```bash
# Déjà présents dans package.json
# jest, @testing-library/react-native, detox
```

## Configuration iOS

### 1. Installation des pods
```bash
cd ios
pod install
cd ..
```

### 2. Info.plist - Permissions
Ajoutez les permissions suivantes dans `ios/YourApp/Info.plist` :

```xml
<!-- Localisation -->
<key>NSLocationWhenInUseUsageDescription</key>
<string>Nous avons besoin de votre position pour vous proposer des itinéraires</string>
<key>NSLocationAlwaysUsageDescription</key>
<string>Nous avons besoin de votre position pour le guidage en temps réel</string>
<key>NSLocationAlwaysAndWhenInUseUsageDescription</key>
<string>Nous avons besoin de votre position pour le guidage en temps réel</string>

<!-- Notifications -->
<key>UIBackgroundModes</key>
<array>
  <string>remote-notification</string>
  <string>location</string>
</array>
```

### 3. Capability - Background Modes
Dans Xcode :
1. Ouvrir le projet dans Xcode
2. Sélectionner le target
3. Onglet "Signing & Capabilities"
4. Ajouter "Background Modes"
5. Cocher :
   - ✅ Location updates
   - ✅ Remote notifications

## Configuration Android

### 1. AndroidManifest.xml
Ajoutez les permissions dans `android/app/src/main/AndroidManifest.xml` :

```xml
<!-- Localisation -->
<uses-permission android:name="android.permission.ACCESS_FINE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_BACKGROUND_LOCATION" />

<!-- Réseau -->
<uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" />

<!-- Vibration -->
<uses-permission android:name="android.permission.VIBRATE" />
```

### 2. build.gradle
Vérifiez que les dépendances Firebase sont présentes dans `android/app/build.gradle` :

```gradle
dependencies {
    // Firebase (déjà présent normalement)
    implementation platform('com.google.firebase:firebase-bom:32.7.0')
    implementation 'com.google.firebase:firebase-messaging'
}
```

## Assets Lottie

### Créer les fichiers d'animation
Créez le dossier `src/Mobile/src/assets/animations/` et ajoutez les fichiers Lottie :

**Sources recommandées :**
- [LottieFiles](https://lottiefiles.com/)
- [Lordicon](https://lordicon.com/)

**Fichiers nécessaires :**
```
src/Mobile/src/assets/animations/
├── loading.json          # Animation de chargement
├── success.json          # Animation de succès
├── error.json            # Animation d'erreur
├── empty-search.json     # Résultats vides
├── empty-favorites.json  # Favoris vides
└── empty-bookings.json   # Réservations vides
```

**Animations recommandées :**
- **loading.json** : Spinner circulaire ou dots
- **success.json** : Checkmark animé
- **error.json** : Icône d'erreur avec rebond
- **empty-search.json** : Loupe avec effet "rien trouvé"
- **empty-favorites.json** : Étoile ou cœur vide
- **empty-bookings.json** : Calendrier ou ticket vide

## Configuration Stripe

### 1. Clé publique
Dans `.env` :
```env
STRIPE_PUBLISHABLE_KEY=pk_test_YOUR_KEY_HERE
```

### 2. Initialisation Stripe
Le code d'initialisation est déjà dans `PaymentScreen`, mais assurez-vous que :
```typescript
import {StripeProvider} from '@stripe/stripe-react-native';

// Dans App.tsx
<StripeProvider publishableKey={STRIPE_PUBLISHABLE_KEY}>
  {/* Votre app */}
</StripeProvider>
```

## Configuration Firebase

### 1. Fichiers de configuration
Assurez-vous d'avoir :
- **iOS** : `ios/GoogleService-Info.plist`
- **Android** : `android/app/google-services.json`

### 2. Topics Firebase
Les topics sont gérés automatiquement par `NotificationService`, pas de configuration supplémentaire.

## Configuration MapLibre

### 1. API Key
Dans `.env` :
```env
MAPLIBRE_API_KEY=YOUR_MAPLIBRE_KEY
```

### 2. Style Map
Configurez l'URL du style dans `src/Mobile/src/config/map.config.ts` :
```typescript
export const MAP_CONFIG = {
  styleURL: 'https://api.maptiler.com/maps/streets/style.json?key=YOUR_KEY',
  // ...
};
```

## Tests E2E (Detox)

### 1. Configuration Detox
Le fichier `.detoxrc.json` doit être créé à la racine du projet mobile :

```json
{
  "testRunner": "jest",
  "runnerConfig": "__tests__/e2e/config.json",
  "apps": {
    "ios.debug": {
      "type": "ios.app",
      "binaryPath": "ios/build/Build/Products/Debug-iphonesimulator/YourApp.app",
      "build": "xcodebuild -workspace ios/YourApp.xcworkspace -scheme YourApp -configuration Debug -sdk iphonesimulator -derivedDataPath ios/build"
    },
    "android.debug": {
      "type": "android.apk",
      "binaryPath": "android/app/build/outputs/apk/debug/app-debug.apk",
      "build": "cd android && ./gradlew assembleDebug assembleAndroidTest -DtestBuildType=debug && cd .."
    }
  },
  "devices": {
    "simulator": {
      "type": "ios.simulator",
      "device": {
        "type": "iPhone 14"
      }
    },
    "emulator": {
      "type": "android.emulator",
      "device": {
        "avdName": "Pixel_4_API_30"
      }
    }
  },
  "configurations": {
    "ios.debug": {
      "device": "simulator",
      "app": "ios.debug"
    },
    "android.debug": {
      "device": "emulator",
      "app": "android.debug"
    }
  }
}
```

### 2. Installer Detox CLI
```bash
npm install -g detox-cli
```

## Vérification de l'installation

### Script de vérification
Créez un script `check-deps.sh` :

```bash
#!/bin/bash

echo "🔍 Vérification des dépendances..."

# Vérifier node_modules
if [ -d "node_modules/@react-native-community/geolocation" ]; then
  echo "✅ Geolocation installé"
else
  echo "❌ Geolocation manquant"
fi

if [ -d "node_modules/@notifee/react-native" ]; then
  echo "✅ Notifee installé"
else
  echo "❌ Notifee manquant"
fi

if [ -d "node_modules/@react-native-community/netinfo" ]; then
  echo "✅ NetInfo installé"
else
  echo "❌ NetInfo manquant"
fi

if [ -d "node_modules/react-native-localize" ]; then
  echo "✅ Localize installé"
else
  echo "❌ Localize manquant"
fi

# Vérifier les assets
if [ -d "src/assets/animations" ]; then
  echo "✅ Dossier animations présent"
else
  echo "❌ Dossier animations manquant"
fi

echo ""
echo "✨ Vérification terminée !"
```

## Installation complète

### Script d'installation rapide
```bash
#!/bin/bash

echo "📦 Installation des dépendances..."

# NPM
npm install @react-native-community/geolocation
npm install @react-native-community/netinfo
npm install @notifee/react-native
npm install react-native-permissions
npm install react-native-localize

# iOS
cd ios
pod install
cd ..

# Créer le dossier animations
mkdir -p src/assets/animations

echo "✅ Installation terminée !"
echo ""
echo "⚠️  N'oubliez pas de :"
echo "  1. Configurer les permissions iOS (Info.plist)"
echo "  2. Configurer les permissions Android (AndroidManifest.xml)"
echo "  3. Télécharger les animations Lottie"
echo "  4. Configurer Firebase"
echo "  5. Configurer Stripe"
echo "  6. Configurer MapLibre"
```

## Troubleshooting

### Problème : "Cannot find module '@react-native-community/geolocation'"
**Solution :**
```bash
npm install @react-native-community/geolocation
cd ios && pod install && cd ..
```

### Problème : "Notifee not initialized"
**Solution :**
Vérifiez que les permissions sont bien configurées dans le AndroidManifest et Info.plist.

### Problème : "NetInfo is null"
**Solution :**
```bash
npm install @react-native-community/netinfo
cd ios && pod install && cd ..
# Redémarrer le Metro bundler
```

### Problème : Animations Lottie ne s'affichent pas
**Solution :**
1. Vérifiez que les fichiers JSON sont bien dans `src/assets/animations/`
2. Vérifiez le require() dans les composants
3. Utilisez des animations Lottie v1 (compatibles avec lottie-react-native)

## Commandes utiles

### Réinstaller toutes les dépendances
```bash
rm -rf node_modules
npm install
cd ios && pod install && cd ..
```

### Nettoyer le cache
```bash
# Metro
npm start -- --reset-cache

# iOS
cd ios && rm -rf build && cd ..

# Android
cd android && ./gradlew clean && cd ..
```

### Rebuild complet
```bash
# iOS
cd ios && pod install && cd ..
npm run ios

# Android
cd android && ./gradlew clean && cd ..
npm run android
```

---

**Note :** Une fois toutes ces dépendances installées et configurées, l'application sera entièrement fonctionnelle avec toutes les nouvelles fonctionnalités !
