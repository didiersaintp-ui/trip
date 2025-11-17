/**
 * Favorites Service
 * Intelligent favorites management with home/work detection
 */

import {storage} from '@services/storage/asyncStorage';
import {Location} from '@types/location.types';
import {Itinerary} from '@types/itinerary.types';
import {locationService} from '../location/LocationService';

export interface FavoritePlace {
  id: string;
  name: string;
  location: Location;
  type: 'home' | 'work' | 'custom';
  icon?: string;
  frequency: number; // How often visited
  lastVisited?: number;
  createdAt: number;
}

export interface FavoriteRoute {
  id: string;
  name: string;
  origin: Location;
  destination: Location;
  frequency: number;
  lastUsed?: number;
  preferredTime?: string; // HH:mm
  createdAt: number;
}

interface FavoritesData {
  places: FavoritePlace[];
  routes: FavoriteRoute[];
}

class FavoritesService {
  private static STORAGE_KEY = 'favorites';
  private data: FavoritesData = {
    places: [],
    routes: [],
  };

  /**
   * Initialize favorites service
   */
  async initialize(): Promise<void> {
    const saved = await storage.getItem<FavoritesData>(
      FavoritesService.STORAGE_KEY
    );
    if (saved) {
      this.data = saved;
    }
    await this.detectHomeAndWork();
  }

  /**
   * Add a favorite place
   */
  async addPlace(
    location: Location,
    type: 'home' | 'work' | 'custom' = 'custom',
    name?: string
  ): Promise<FavoritePlace> {
    const place: FavoritePlace = {
      id: Date.now().toString(),
      name: name || location.name || 'Unnamed Place',
      location,
      type,
      frequency: 0,
      createdAt: Date.now(),
    };

    // Remove existing place of same type if home/work
    if (type === 'home' || type === 'work') {
      this.data.places = this.data.places.filter((p) => p.type !== type);
    }

    this.data.places.push(place);
    await this.save();
    return place;
  }

  /**
   * Remove a favorite place
   */
  async removePlace(id: string): Promise<void> {
    this.data.places = this.data.places.filter((p) => p.id !== id);
    await this.save();
  }

  /**
   * Update place frequency
   */
  async updatePlaceFrequency(id: string): Promise<void> {
    const place = this.data.places.find((p) => p.id === id);
    if (place) {
      place.frequency++;
      place.lastVisited = Date.now();
      await this.save();
    }
  }

  /**
   * Get all favorite places
   */
  getPlaces(): FavoritePlace[] {
    return [...this.data.places].sort((a, b) => b.frequency - a.frequency);
  }

  /**
   * Get place by type
   */
  getPlaceByType(
    type: 'home' | 'work' | 'custom'
  ): FavoritePlace | undefined {
    return this.data.places.find((p) => p.type === type);
  }

  /**
   * Get home location
   */
  getHome(): FavoritePlace | undefined {
    return this.getPlaceByType('home');
  }

  /**
   * Get work location
   */
  getWork(): FavoritePlace | undefined {
    return this.getPlaceByType('work');
  }

  /**
   * Add a favorite route
   */
  async addRoute(
    origin: Location,
    destination: Location,
    name?: string
  ): Promise<FavoriteRoute> {
    const route: FavoriteRoute = {
      id: Date.now().toString(),
      name:
        name ||
        `${origin.name || 'Unknown'} → ${destination.name || 'Unknown'}`,
      origin,
      destination,
      frequency: 0,
      createdAt: Date.now(),
    };

    this.data.routes.push(route);
    await this.save();
    return route;
  }

  /**
   * Remove a favorite route
   */
  async removeRoute(id: string): Promise<void> {
    this.data.routes = this.data.routes.filter((r) => r.id !== id);
    await this.save();
  }

  /**
   * Update route frequency
   */
  async updateRouteFrequency(id: string): Promise<void> {
    const route = this.data.routes.find((r) => r.id === id);
    if (route) {
      route.frequency++;
      route.lastUsed = Date.now();
      await this.save();
    }
  }

  /**
   * Get all favorite routes
   */
  getRoutes(): FavoriteRoute[] {
    return [...this.data.routes].sort((a, b) => b.frequency - a.frequency);
  }

  /**
   * Get route suggestions based on time of day
   */
  getRouteSuggestions(): FavoriteRoute[] {
    const now = new Date();
    const hour = now.getHours();

    // Morning (6-11): Suggest home to work
    if (hour >= 6 && hour < 11) {
      const home = this.getHome();
      const work = this.getWork();
      if (home && work) {
        return [
          {
            id: 'home-to-work',
            name: 'Home → Work',
            origin: home.location,
            destination: work.location,
            frequency: 0,
            createdAt: Date.now(),
          },
        ];
      }
    }

    // Evening (17-21): Suggest work to home
    if (hour >= 17 && hour < 21) {
      const home = this.getHome();
      const work = this.getWork();
      if (home && work) {
        return [
          {
            id: 'work-to-home',
            name: 'Work → Home',
            origin: work.location,
            destination: home.location,
            frequency: 0,
            createdAt: Date.now(),
          },
        ];
      }
    }

    // Otherwise, return most frequent routes
    return this.getRoutes().slice(0, 3);
  }

  /**
   * Detect home and work locations based on usage patterns
   */
  private async detectHomeAndWork(): Promise<void> {
    // This is a simplified detection logic
    // In a real app, you would analyze location history patterns

    const hasHome = this.data.places.some((p) => p.type === 'home');
    const hasWork = this.data.places.some((p) => p.type === 'work');

    if (!hasHome || !hasWork) {
      // TODO: Implement pattern detection from location history
      console.log('Home/Work detection not implemented yet');
    }
  }

  /**
   * Check if a location is a favorite
   */
  isFavoritePlace(location: Location): boolean {
    return this.data.places.some((place) => {
      const distance = locationService.calculateDistance(
        place.location.latitude,
        place.location.longitude,
        location.latitude,
        location.longitude
      );
      return distance < 100; // Within 100 meters
    });
  }

  /**
   * Check if a route is a favorite
   */
  isFavoriteRoute(origin: Location, destination: Location): boolean {
    return this.data.routes.some((route) => {
      const originDistance = locationService.calculateDistance(
        route.origin.latitude,
        route.origin.longitude,
        origin.latitude,
        origin.longitude
      );
      const destDistance = locationService.calculateDistance(
        route.destination.latitude,
        route.destination.longitude,
        destination.latitude,
        destination.longitude
      );
      return originDistance < 100 && destDistance < 100;
    });
  }

  /**
   * Find favorite place by location
   */
  findPlaceByLocation(location: Location): FavoritePlace | undefined {
    return this.data.places.find((place) => {
      const distance = locationService.calculateDistance(
        place.location.latitude,
        place.location.longitude,
        location.latitude,
        location.longitude
      );
      return distance < 100;
    });
  }

  /**
   * Find favorite route by origin and destination
   */
  findRouteByLocations(
    origin: Location,
    destination: Location
  ): FavoriteRoute | undefined {
    return this.data.routes.find((route) => {
      const originDistance = locationService.calculateDistance(
        route.origin.latitude,
        route.origin.longitude,
        origin.latitude,
        origin.longitude
      );
      const destDistance = locationService.calculateDistance(
        route.destination.latitude,
        route.destination.longitude,
        destination.latitude,
        destination.longitude
      );
      return originDistance < 100 && destDistance < 100;
    });
  }

  /**
   * Save favorites to storage
   */
  private async save(): Promise<void> {
    await storage.setItem(FavoritesService.STORAGE_KEY, this.data);
  }

  /**
   * Clear all favorites
   */
  async clear(): Promise<void> {
    this.data = {
      places: [],
      routes: [],
    };
    await this.save();
  }
}

export const favoritesService = new FavoritesService();
