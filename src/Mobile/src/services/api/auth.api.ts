/**
 * Auth API
 */

import {apiClient} from './client';
import {API_CONFIG} from '@config/api.config';
import {LoginCredentials, RegisterData, AuthResponse} from '@types/auth.types';

export const authApi = {
  login: async (credentials: LoginCredentials): Promise<AuthResponse> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.LOGIN, credentials);
  },

  register: async (data: RegisterData): Promise<AuthResponse> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.REGISTER, data);
  },

  logout: async (): Promise<void> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.LOGOUT);
  },

  forgotPassword: async (email: string): Promise<void> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.FORGOT_PASSWORD, {email});
  },

  resetPassword: async (token: string, password: string): Promise<void> => {
    return apiClient.post(API_CONFIG.ENDPOINTS.RESET_PASSWORD, {token, password});
  },
};
