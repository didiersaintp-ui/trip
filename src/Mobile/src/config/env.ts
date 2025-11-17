/**
 * Environment configuration
 * Load variables from .env files or environment
 */

export const ENV = {
  // API Configuration
  API_BASE_URL: process.env.API_BASE_URL || 'https://api.maas.example.com',
  API_TIMEOUT: 30000,

  // Map Configuration
  MAPLIBRE_API_KEY: process.env.MAPLIBRE_API_KEY || '',
  GOOGLE_MAPS_API_KEY: process.env.GOOGLE_MAPS_API_KEY || '',

  // Firebase Configuration
  FIREBASE_API_KEY: process.env.FIREBASE_API_KEY || '',
  FIREBASE_AUTH_DOMAIN: process.env.FIREBASE_AUTH_DOMAIN || '',
  FIREBASE_PROJECT_ID: process.env.FIREBASE_PROJECT_ID || '',
  FIREBASE_STORAGE_BUCKET: process.env.FIREBASE_STORAGE_BUCKET || '',
  FIREBASE_MESSAGING_SENDER_ID: process.env.FIREBASE_MESSAGING_SENDER_ID || '',
  FIREBASE_APP_ID: process.env.FIREBASE_APP_ID || '',

  // Stripe Configuration
  STRIPE_PUBLISHABLE_KEY: process.env.STRIPE_PUBLISHABLE_KEY || '',

  // Feature Flags
  ENABLE_ANALYTICS: process.env.ENABLE_ANALYTICS === 'true',
  ENABLE_CRASH_REPORTING: process.env.ENABLE_CRASH_REPORTING === 'true',

  // App Configuration
  APP_ENV: (process.env.APP_ENV as 'development' | 'staging' | 'production') || 'development',
  IS_DEV: process.env.APP_ENV !== 'production',
};

export default ENV;
