/**
 * Location Service
 * Manages geolocation, geofencing, and battery-efficient tracking
 */

import Geolocation from '@react-native-community/geolocation';
import {Platform, PermissionsAndroid} from 'react-native';
import {check, request, PERMISSIONS, RESULTS} from 'react-native-permissions';

export interface Location {
  latitude: number;
  longitude: number;
  accuracy: number;
  altitude?: number;
  heading?: number;
  speed?: number;
  timestamp: number;
}

export interface GeofenceRegion {
  id: string;
  latitude: number;
  longitude: number;
  radius: number; // in meters
  onEnter?: () => void;
  onExit?: () => void;
}

class LocationService {
  private watchId: number | null = null;
  private currentLocation: Location | null = null;
  private geofences: Map<string, GeofenceRegion> = new Map();
  private locationCallbacks: Set<(location: Location) => void> = new Set();
  private isTracking = false;

  /**
   * Initialize the location service
   */
  async initialize(): Promise<boolean> {
    const hasPermission = await this.requestPermission();
    if (hasPermission) {
      await this.getCurrentLocation();
    }
    return hasPermission;
  }

  /**
   * Request location permissions
   */
  async requestPermission(): Promise<boolean> {
    try {
      if (Platform.OS === 'android') {
        const granted = await PermissionsAndroid.request(
          PermissionsAndroid.PERMISSIONS.ACCESS_FINE_LOCATION,
          {
            title: 'Location Permission',
            message: 'This app needs access to your location for navigation',
            buttonPositive: 'OK',
          }
        );
        return granted === PermissionsAndroid.RESULTS.GRANTED;
      } else {
        const result = await request(PERMISSIONS.IOS.LOCATION_WHEN_IN_USE);
        return result === RESULTS.GRANTED;
      }
    } catch (error) {
      console.error('Error requesting location permission:', error);
      return false;
    }
  }

  /**
   * Check if location permission is granted
   */
  async hasPermission(): Promise<boolean> {
    try {
      if (Platform.OS === 'android') {
        const result = await check(PERMISSIONS.ANDROID.ACCESS_FINE_LOCATION);
        return result === RESULTS.GRANTED;
      } else {
        const result = await check(PERMISSIONS.IOS.LOCATION_WHEN_IN_USE);
        return result === RESULTS.GRANTED;
      }
    } catch (error) {
      console.error('Error checking location permission:', error);
      return false;
    }
  }

  /**
   * Get current location (one-time)
   */
  async getCurrentLocation(): Promise<Location | null> {
    return new Promise((resolve) => {
      Geolocation.getCurrentPosition(
        (position) => {
          const location: Location = {
            latitude: position.coords.latitude,
            longitude: position.coords.longitude,
            accuracy: position.coords.accuracy,
            altitude: position.coords.altitude ?? undefined,
            heading: position.coords.heading ?? undefined,
            speed: position.coords.speed ?? undefined,
            timestamp: position.timestamp,
          };
          this.currentLocation = location;
          resolve(location);
        },
        (error) => {
          console.error('Error getting current location:', error);
          resolve(null);
        },
        {
          enableHighAccuracy: true,
          timeout: 15000,
          maximumAge: 10000,
        }
      );
    });
  }

  /**
   * Start continuous location tracking
   */
  startTracking(options?: {
    highAccuracy?: boolean;
    distanceFilter?: number;
    interval?: number;
  }) {
    if (this.isTracking) {
      return;
    }

    const {
      highAccuracy = false,
      distanceFilter = 10, // meters
      interval = 5000, // 5 seconds
    } = options || {};

    this.watchId = Geolocation.watchPosition(
      (position) => {
        const location: Location = {
          latitude: position.coords.latitude,
          longitude: position.coords.longitude,
          accuracy: position.coords.accuracy,
          altitude: position.coords.altitude ?? undefined,
          heading: position.coords.heading ?? undefined,
          speed: position.coords.speed ?? undefined,
          timestamp: position.timestamp,
        };

        this.currentLocation = location;
        this.checkGeofences(location);
        this.notifyLocationChange(location);
      },
      (error) => {
        console.error('Error watching location:', error);
      },
      {
        enableHighAccuracy: highAccuracy,
        distanceFilter,
        interval,
        fastestInterval: interval / 2,
      }
    );

    this.isTracking = true;
  }

  /**
   * Stop location tracking
   */
  stopTracking() {
    if (this.watchId !== null) {
      Geolocation.clearWatch(this.watchId);
      this.watchId = null;
      this.isTracking = false;
    }
  }

  /**
   * Subscribe to location updates
   */
  subscribeToLocationUpdates(callback: (location: Location) => void): () => void {
    this.locationCallbacks.add(callback);
    return () => {
      this.locationCallbacks.delete(callback);
    };
  }

  /**
   * Notify all subscribers of location change
   */
  private notifyLocationChange(location: Location) {
    this.locationCallbacks.forEach((callback) => callback(location));
  }

  /**
   * Add a geofence region
   */
  addGeofence(region: GeofenceRegion) {
    this.geofences.set(region.id, region);
  }

  /**
   * Remove a geofence region
   */
  removeGeofence(id: string) {
    this.geofences.delete(id);
  }

  /**
   * Clear all geofences
   */
  clearGeofences() {
    this.geofences.clear();
  }

  /**
   * Check if current location is within any geofence
   */
  private checkGeofences(location: Location) {
    this.geofences.forEach((region) => {
      const distance = this.calculateDistance(
        location.latitude,
        location.longitude,
        region.latitude,
        region.longitude
      );

      if (distance <= region.radius && region.onEnter) {
        region.onEnter();
      } else if (distance > region.radius && region.onExit) {
        region.onExit();
      }
    });
  }

  /**
   * Calculate distance between two coordinates (Haversine formula)
   */
  calculateDistance(
    lat1: number,
    lon1: number,
    lat2: number,
    lon2: number
  ): number {
    const R = 6371e3; // Earth radius in meters
    const φ1 = (lat1 * Math.PI) / 180;
    const φ2 = (lat2 * Math.PI) / 180;
    const Δφ = ((lat2 - lat1) * Math.PI) / 180;
    const Δλ = ((lon2 - lon1) * Math.PI) / 180;

    const a =
      Math.sin(Δφ / 2) * Math.sin(Δφ / 2) +
      Math.cos(φ1) * Math.cos(φ2) * Math.sin(Δλ / 2) * Math.sin(Δλ / 2);
    const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));

    return R * c; // Distance in meters
  }

  /**
   * Calculate bearing between two coordinates
   */
  calculateBearing(
    lat1: number,
    lon1: number,
    lat2: number,
    lon2: number
  ): number {
    const φ1 = (lat1 * Math.PI) / 180;
    const φ2 = (lat2 * Math.PI) / 180;
    const Δλ = ((lon2 - lon1) * Math.PI) / 180;

    const y = Math.sin(Δλ) * Math.cos(φ2);
    const x =
      Math.cos(φ1) * Math.sin(φ2) -
      Math.sin(φ1) * Math.cos(φ2) * Math.cos(Δλ);

    const θ = Math.atan2(y, x);
    return ((θ * 180) / Math.PI + 360) % 360; // Bearing in degrees
  }

  /**
   * Calculate ETA based on current location and destination
   */
  calculateETA(
    destinationLat: number,
    destinationLon: number,
    averageSpeed: number = 1.4 // m/s (walking speed)
  ): number | null {
    if (!this.currentLocation) {
      return null;
    }

    const distance = this.calculateDistance(
      this.currentLocation.latitude,
      this.currentLocation.longitude,
      destinationLat,
      destinationLon
    );

    return Math.round(distance / averageSpeed); // ETA in seconds
  }

  /**
   * Get last known location
   */
  getLastKnownLocation(): Location | null {
    return this.currentLocation;
  }

  /**
   * Check if user is moving
   */
  isUserMoving(): boolean {
    if (!this.currentLocation || !this.currentLocation.speed) {
      return false;
    }
    return this.currentLocation.speed > 0.5; // 0.5 m/s threshold
  }
}

export const locationService = new LocationService();
