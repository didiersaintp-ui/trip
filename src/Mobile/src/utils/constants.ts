/**
 * App constants
 */

export const CONSTANTS = {
  MAX_PASSENGERS: 10,
  MAX_WALKING_DISTANCE: 5000, // meters
  MAX_WAITING_TIME: 60, // minutes
  DEFAULT_TIMEOUT: 30000, // ms
  CACHE_DURATION: 300000, // 5 minutes
};

export const STORAGE_KEYS = {
  AUTH_TOKEN: '@maas/auth_token',
  REFRESH_TOKEN: '@maas/refresh_token',
  USER: '@maas/user',
  PREFERENCES: '@maas/preferences',
  FAVORITES: '@maas/favorites',
  ONBOARDING_COMPLETED: '@maas/onboarding_completed',
};
