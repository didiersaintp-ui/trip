/**
 * User related types
 */

export interface UserPreferences {
  language: 'fr' | 'en';
  theme: 'light' | 'dark' | 'auto';
  notifications: {
    push: boolean;
    email: boolean;
    sms: boolean;
  };
  accessibility: {
    wheelchairAccessible: boolean;
    reducedMobility: boolean;
    visualImpairment: boolean;
  };
  transportPreferences: {
    preferredModes: TransportMode[];
    avoidModes: TransportMode[];
    maxWalkingDistance: number; // in meters
    maxWaitingTime: number; // in minutes
  };
}

export interface FavoriteAddress {
  id: string;
  label: string;
  address: string;
  location: {
    latitude: number;
    longitude: number;
  };
  type: 'home' | 'work' | 'custom';
  createdAt: string;
}

export interface PaymentMethod {
  id: string;
  type: 'card' | 'apple_pay' | 'google_pay' | 'paypal';
  last4?: string;
  brand?: string;
  expiryMonth?: number;
  expiryYear?: number;
  isDefault: boolean;
  createdAt: string;
}

export type TransportMode =
  | 'walk'
  | 'bike'
  | 'scooter'
  | 'bus'
  | 'metro'
  | 'tram'
  | 'train'
  | 'car'
  | 'taxi'
  | 'rideshare';
