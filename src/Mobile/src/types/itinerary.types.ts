/**
 * Itinerary and routing types
 */

import {TransportMode} from './user.types';
import {Location} from './location.types';

export interface ItinerarySearchParams {
  origin: Location;
  destination: Location;
  departureTime?: string;
  arrivalTime?: string;
  modes?: TransportMode[];
  maxWalkingDistance?: number;
  wheelchairAccessible?: boolean;
}

export interface Itinerary {
  id: string;
  origin: Location;
  destination: Location;
  legs: Leg[];
  duration: number; // in seconds
  distance: number; // in meters
  walkingDistance: number; // in meters
  price: Price;
  emissions: number; // CO2 in grams
  departureTime: string;
  arrivalTime: string;
  transfers: number;
  isWheelchairAccessible: boolean;
  score: number; // Weighted score for comparison
}

export interface Leg {
  id: string;
  mode: TransportMode;
  from: Stop;
  to: Stop;
  departureTime: string;
  arrivalTime: string;
  duration: number; // in seconds
  distance: number; // in meters
  route?: Route;
  steps?: Step[];
  polyline?: string; // Encoded polyline
  realtime?: RealtimeInfo;
}

export interface Stop {
  id?: string;
  name: string;
  location: Location;
  platform?: string;
  stopCode?: string;
}

export interface Route {
  id: string;
  shortName: string;
  longName: string;
  color: string;
  textColor: string;
  type: TransportMode;
  agency?: Agency;
}

export interface Agency {
  id: string;
  name: string;
  url?: string;
  logo?: string;
}

export interface Step {
  instruction: string;
  distance: number;
  duration: number;
  polyline?: string;
}

export interface RealtimeInfo {
  delay: number; // in seconds
  isRealtime: boolean;
  occupancy?: 'low' | 'medium' | 'high';
  vehiclePosition?: Location;
}

export interface Price {
  amount: number;
  currency: string;
  breakdown?: PriceBreakdown[];
}

export interface PriceBreakdown {
  legId: string;
  amount: number;
  description: string;
}

export interface ItineraryFilters {
  sortBy: 'fastest' | 'cheapest' | 'greenest' | 'balanced';
  maxPrice?: number;
  maxDuration?: number;
  maxTransfers?: number;
  modes?: TransportMode[];
}
