/**
 * Routing API
 */

import {apiClient} from './client';
import {API_CONFIG} from '@config/api.config';
import {ItinerarySearchParams, Itinerary} from '@types/itinerary.types';

export const routingApi = {
  searchItineraries: async (params: ItinerarySearchParams): Promise<Itinerary[]> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.SEARCH_ITINERARIES, params);
  },

  getItinerary: async (id: string): Promise<Itinerary> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.GET_ITINERARY.replace(':id', id));
  },
};
