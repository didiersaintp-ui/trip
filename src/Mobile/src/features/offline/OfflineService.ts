/**
 * Offline Service
 * Handle offline mode and data caching
 */

import NetInfo from '@react-native-community/netinfo';
import {storage} from '@services/storage/asyncStorage';

class OfflineService {
  private isOnline = true;

  initialize() {
    NetInfo.addEventListener(state => {
      this.isOnline = state.isConnected ?? false;
      console.log('Network status:', this.isOnline ? 'Online' : 'Offline');
    });
  }

  getNetworkStatus(): boolean {
    return this.isOnline;
  }

  async cacheData(key: string, data: any): Promise<void> {
    await storage.setItem(`offline_${key}`, {
      data,
      timestamp: Date.now(),
    });
  }

  async getCachedData<T>(key: string, maxAge: number = 300000): Promise<T | null> {
    const cached = await storage.getItem<{data: T; timestamp: number}>(`offline_${key}`);
    
    if (!cached) return null;
    
    const age = Date.now() - cached.timestamp;
    if (age > maxAge) {
      await storage.removeItem(`offline_${key}`);
      return null;
    }
    
    return cached.data;
  }
}

export const offlineService = new OfflineService();
