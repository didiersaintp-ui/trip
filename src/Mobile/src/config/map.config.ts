/**
 * Map configuration
 */

import ENV from './env';
import {MapRegion} from '@types/location.types';

export const MAP_CONFIG = {
  // Default region (Paris, France)
  DEFAULT_REGION: {
    latitude: 48.8566,
    longitude: 2.3522,
    latitudeDelta: 0.0922,
    longitudeDelta: 0.0421,
  } as MapRegion,

  // Map style URL (MapLibre)
  STYLE_URL: 'https://demotiles.maplibre.org/style.json',

  // Map settings
  SHOW_USER_LOCATION: true,
  FOLLOW_USER_LOCATION: true,
  SHOW_COMPASS: true,
  SHOW_SCALE: true,
  PITCH_ENABLED: true,
  ROTATE_ENABLED: true,
  SCROLL_ENABLED: true,
  ZOOM_ENABLED: true,

  // Animation
  ANIMATION_DURATION: 300,

  // Markers
  MARKER_COLORS: {
    origin: '#00C853',
    destination: '#FF1744',
    stop: '#2196F3',
    poi: '#FFC107',
  },

  // Polyline
  POLYLINE_WIDTH: 4,
  POLYLINE_COLORS: {
    walk: '#757575',
    bike: '#4CAF50',
    scooter: '#00BCD4',
    bus: '#FF9800',
    metro: '#9C27B0',
    tram: '#E91E63',
    train: '#3F51B5',
    car: '#F44336',
    taxi: '#FFEB3B',
    rideshare: '#00E676',
  },

  // Clustering
  CLUSTER_RADIUS: 50,
  CLUSTER_MAX_ZOOM: 14,

  // API Keys
  MAPLIBRE_API_KEY: ENV.MAPLIBRE_API_KEY,
  GOOGLE_MAPS_API_KEY: ENV.GOOGLE_MAPS_API_KEY,
};

export default MAP_CONFIG;
