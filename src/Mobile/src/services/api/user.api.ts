/**
 * User API
 */

import {apiClient} from './client';
import {API_CONFIG} from '@config/api.config';
import {User} from '@types/auth.types';
import {UserPreferences, FavoriteAddress, PaymentMethod} from '@types/user.types';

export const userApi = {
  getProfile: async (): Promise<User> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.USER_PROFILE);
  },

  updateProfile: async (data: Partial<User>): Promise<User> => {
    return apiClient.put(API_CONFIG.ENDPOINTS.USER_PROFILE, data);
  },

  getPreferences: async (): Promise<UserPreferences> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.USER_PREFERENCES);
  },

  updatePreferences: async (preferences: Partial<UserPreferences>): Promise<UserPreferences> => {
    return apiClient.put(API_CONFIG.ENDPOINTS.USER_PREFERENCES, preferences);
  },

  getFavorites: async (): Promise<FavoriteAddress[]> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.USER_FAVORITES);
  },

  addFavorite: async (favorite: Omit<FavoriteAddress, 'id' | 'createdAt'>): Promise<FavoriteAddress> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.USER_FAVORITES, favorite);
  },

  removeFavorite: async (id: string): Promise<void> => {
    return apiClient.delete(`${API_CONFIG.ENDPOINTS.USER_FAVORITES}/${id}`);
  },

  getPaymentMethods: async (): Promise<PaymentMethod[]> => {
    return apiClient.get(API_CONFIG.ENDPOINTS.USER_PAYMENT_METHODS);
  },
};
