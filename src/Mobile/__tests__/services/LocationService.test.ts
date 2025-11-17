/**
 * LocationService Tests
 * Unit tests for location service
 */

import {locationService} from '@services/location/LocationService';

describe('LocationService', () => {
  describe('calculateDistance', () => {
    it('should calculate distance between two points correctly', () => {
      // Paris to London (approx 343 km)
      const distance = locationService.calculateDistance(
        48.8566, 2.3522,  // Paris
        51.5074, -0.1278  // London
      );

      expect(distance).toBeGreaterThan(340000); // > 340 km
      expect(distance).toBeLessThan(345000);    // < 345 km
    });

    it('should return 0 for same coordinates', () => {
      const distance = locationService.calculateDistance(
        48.8566, 2.3522,
        48.8566, 2.3522
      );

      expect(distance).toBe(0);
    });

    it('should handle negative coordinates', () => {
      const distance = locationService.calculateDistance(
        -33.8688, 151.2093,  // Sydney
        -37.8136, 144.9631   // Melbourne
      );

      expect(distance).toBeGreaterThan(700000); // > 700 km
    });
  });

  describe('calculateBearing', () => {
    it('should calculate bearing correctly', () => {
      // North bearing
      const bearing = locationService.calculateBearing(
        48.8566, 2.3522,
        49.8566, 2.3522
      );

      expect(bearing).toBeCloseTo(0, 0); // North is 0 degrees
    });

    it('should return value between 0 and 360', () => {
      const bearing = locationService.calculateBearing(
        48.8566, 2.3522,
        51.5074, -0.1278
      );

      expect(bearing).toBeGreaterThanOrEqual(0);
      expect(bearing).toBeLessThan(360);
    });
  });

  describe('calculateETA', () => {
    it('should calculate ETA based on distance and speed', () => {
      // Mock current location
      (locationService as any).currentLocation = {
        latitude: 48.8566,
        longitude: 2.3522,
        accuracy: 10,
        timestamp: Date.now(),
      };

      // Destination 1400 meters away, at 1.4 m/s = 1000 seconds
      const eta = locationService.calculateETA(
        48.8692,
        2.3522,
        1.4
      );

      expect(eta).toBeCloseTo(1000, -2); // Allow some margin
    });

    it('should return null if no current location', () => {
      (locationService as any).currentLocation = null;

      const eta = locationService.calculateETA(
        48.8692,
        2.3522
      );

      expect(eta).toBeNull();
    });
  });
});
