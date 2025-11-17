/**
 * Location and geocoding types
 */

export interface Location {
  latitude: number;
  longitude: number;
  address?: string;
  name?: string;
}

export interface GeocodingResult {
  id: string;
  name: string;
  address: string;
  location: Location;
  type: 'address' | 'poi' | 'stop' | 'station';
  category?: string;
  distance?: number; // Distance from search point
}

export interface BoundingBox {
  northeast: Location;
  southwest: Location;
}

export interface MapRegion {
  latitude: number;
  longitude: number;
  latitudeDelta: number;
  longitudeDelta: number;
}
