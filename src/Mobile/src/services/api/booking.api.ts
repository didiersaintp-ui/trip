/**
 * Booking API
 */

import {apiClient} from './client';
import {API_CONFIG} from '@config/api.config';
import {Booking, BookingFilters} from '@types/booking.types';

export const bookingApi = {
  createBooking: async (data: any): Promise<Booking> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.CREATE_BOOKING, data);
  },

  getBooking: async (id: string): Promise<Booking> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.GET_BOOKING.replace(':id', id));
  },

  listBookings: async (filters?: BookingFilters): Promise<Booking[]> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.LIST_BOOKINGS, {params: filters});
  },

  cancelBooking: async (id: string): Promise<void> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.CANCEL_BOOKING.replace(':id', id));
  },

  getTicket: async (id: string): Promise<any> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.GET_TICKET.replace(':id', id));
  },
};
