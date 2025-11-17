/**
 * Auth Storage
 * Secure storage for authentication tokens
 */

import * as Keychain from 'react-native-keychain';
import {AuthTokens} from '@types/auth.types';

const SERVICE_NAME = 'com.maas.mobile';

export const setAuthTokens = async (tokens: AuthTokens): Promise<void> => {
  await Keychain.setGenericPassword('auth', JSON.stringify(tokens), {
    service: SERVICE_NAME,
  });
};

export const getAuthTokens = async (): Promise<AuthTokens | null> => {
  try {
    const credentials = await Keychain.getGenericPassword({service: SERVICE_NAME});
    if (credentials) {
      return JSON.parse(credentials.password) as AuthTokens;
    }
    return null;
  } catch (error) {
    console.error('Error getting auth tokens:', error);
    return null;
  }
};

export const clearAuthTokens = async (): Promise<void> => {
  await Keychain.resetGenericPassword({service: SERVICE_NAME});
};
