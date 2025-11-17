/**
 * API endpoints configuration
 */

import ENV from './env';

export const API_CONFIG = {
  BASE_URL: ENV.API_BASE_URL,
  TIMEOUT: ENV.API_TIMEOUT,

  ENDPOINTS: {
    // Auth
    LOGIN: '/auth/login',
    REGISTER: '/auth/register',
    REFRESH_TOKEN: '/auth/refresh',
    LOGOUT: '/auth/logout',
    FORGOT_PASSWORD: '/auth/forgot-password',
    RESET_PASSWORD: '/auth/reset-password',

    // User
    USER_PROFILE: '/user/profile',
    USER_PREFERENCES: '/user/preferences',
    USER_FAVORITES: '/user/favorites',
    USER_PAYMENT_METHODS: '/user/payment-methods',

    // Routing
    SEARCH_ITINERARIES: '/routing/search',
    GET_ITINERARY: '/routing/itinerary',

    // Geocoding
    GEOCODE_SEARCH: '/geocoding/search',
    GEOCODE_REVERSE: '/geocoding/reverse',
    GEOCODE_AUTOCOMPLETE: '/geocoding/autocomplete',

    // Booking
    CREATE_BOOKING: '/bookings',
    GET_BOOKING: '/bookings/:id',
    LIST_BOOKINGS: '/bookings',
    CANCEL_BOOKING: '/bookings/:id/cancel',
    GET_TICKET: '/bookings/:id/ticket',

    // Payment
    CREATE_PAYMENT_INTENT: '/payments/intent',
    CONFIRM_PAYMENT: '/payments/confirm',
    GET_PAYMENT: '/payments/:id',

    // Notifications
    GET_NOTIFICATIONS: '/notifications',
    MARK_READ: '/notifications/:id/read',
    UPDATE_FCM_TOKEN: '/notifications/fcm-token',

    // Realtime
    WEBSOCKET: '/ws',
  },
};

export default API_CONFIG;
