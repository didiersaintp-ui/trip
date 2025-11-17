/**
 * Offline Service
 * Handle offline mode, data caching, and action queue
 * Features: Smart caching, offline action queue, network status monitoring
 */

import NetInfo, {NetInfoState} from '@react-native-community/netinfo';
import {storage} from '@services/storage/asyncStorage';

export interface CachedData<T> {
  data: T;
  timestamp: number;
  expiresAt?: number;
}

export interface OfflineAction {
  id: string;
  type: 'booking' | 'favorite' | 'search' | 'update';
  payload: any;
  timestamp: number;
  retries: number;
}

export interface CacheConfig {
  maxAge?: number; // milliseconds
  staleWhileRevalidate?: boolean;
}

class OfflineService {
  private static CACHE_PREFIX = 'offline_cache_';
  private static QUEUE_KEY = 'offline_queue';
  private static MAX_RETRIES = 3;

  private isOnline = true;
  private actionQueue: OfflineAction[] = [];
  private statusCallbacks: Set<(isOnline: boolean) => void> = new Set();
  private unsubscribeNetInfo: (() => void) | null = null;

  /**
   * Initialize offline service
   */
  async initialize() {
    // Load action queue from storage
    await this.loadQueue();

    // Setup network listener
    this.unsubscribeNetInfo = NetInfo.addEventListener(this.handleNetworkChange.bind(this));

    // Get initial network status
    const state = await NetInfo.fetch();
    this.isOnline = state.isConnected ?? false;
    console.log('Initial network status:', this.isOnline ? 'Online' : 'Offline');

    // Process queue if online
    if (this.isOnline) {
      await this.processQueue();
    }
  }

  /**
   * Cleanup
   */
  destroy() {
    if (this.unsubscribeNetInfo) {
      this.unsubscribeNetInfo();
      this.unsubscribeNetInfo = null;
    }
  }

  /**
   * Handle network change
   */
  private async handleNetworkChange(state: NetInfoState) {
    const wasOnline = this.isOnline;
    this.isOnline = state.isConnected ?? false;

    console.log('Network status changed:', this.isOnline ? 'Online' : 'Offline');

    // Notify callbacks
    this.notifyStatusChange(this.isOnline);

    // Process queue when going online
    if (!wasOnline && this.isOnline) {
      console.log('Back online, processing queue...');
      await this.processQueue();
    }
  }

  /**
   * Get current network status
   */
  getNetworkStatus(): boolean {
    return this.isOnline;
  }

  /**
   * Subscribe to network status changes
   */
  subscribeToNetworkStatus(callback: (isOnline: boolean) => void): () => void {
    this.statusCallbacks.add(callback);
    // Immediately notify with current status
    callback(this.isOnline);
    return () => {
      this.statusCallbacks.delete(callback);
    };
  }

  /**
   * Notify all subscribers of network status change
   */
  private notifyStatusChange(isOnline: boolean) {
    this.statusCallbacks.forEach((callback) => callback(isOnline));
  }

  /**
   * Cache data with optional expiration
   */
  async cacheData<T>(
    key: string,
    data: T,
    config?: CacheConfig
  ): Promise<void> {
    const {maxAge} = config || {};

    const cached: CachedData<T> = {
      data,
      timestamp: Date.now(),
      expiresAt: maxAge ? Date.now() + maxAge : undefined,
    };

    await storage.setItem(`${OfflineService.CACHE_PREFIX}${key}`, cached);
  }

  /**
   * Get cached data
   */
  async getCachedData<T>(
    key: string,
    config?: CacheConfig
  ): Promise<T | null> {
    const {maxAge = 300000, staleWhileRevalidate = false} = config || {};

    const cached = await storage.getItem<CachedData<T>>(
      `${OfflineService.CACHE_PREFIX}${key}`
    );

    if (!cached) return null;

    const now = Date.now();

    // Check if explicitly expired
    if (cached.expiresAt && now > cached.expiresAt) {
      if (!staleWhileRevalidate) {
        await this.removeCachedData(key);
        return null;
      }
      // Return stale data but mark for revalidation
      console.log(`Returning stale data for ${key}, needs revalidation`);
    }

    // Check age-based expiration
    const age = now - cached.timestamp;
    if (age > maxAge) {
      if (!staleWhileRevalidate) {
        await this.removeCachedData(key);
        return null;
      }
    }

    return cached.data;
  }

  /**
   * Remove cached data
   */
  async removeCachedData(key: string): Promise<void> {
    await storage.removeItem(`${OfflineService.CACHE_PREFIX}${key}`);
  }

  /**
   * Clear all cached data
   */
  async clearCache(): Promise<void> {
    // This is a simple implementation
    // In a real app, you'd iterate through all keys with the prefix
    console.log('Clearing all cached data');
    // TODO: Implement proper cache clearing
  }

  /**
   * Cache search results
   */
  async cacheSearchResults(
    origin: string,
    destination: string,
    results: any
  ): Promise<void> {
    const key = `search_${origin}_${destination}`;
    await this.cacheData(key, results, {maxAge: 600000}); // 10 minutes
  }

  /**
   * Get cached search results
   */
  async getCachedSearchResults(
    origin: string,
    destination: string
  ): Promise<any | null> {
    const key = `search_${origin}_${destination}`;
    return this.getCachedData(key, {staleWhileRevalidate: true});
  }

  /**
   * Cache favorite routes
   */
  async cacheFavoriteRoutes(routes: any[]): Promise<void> {
    await this.cacheData('favorite_routes', routes);
  }

  /**
   * Get cached favorite routes
   */
  async getCachedFavoriteRoutes(): Promise<any[] | null> {
    return this.getCachedData('favorite_routes');
  }

  /**
   * Cache map data for offline use
   */
  async cacheMapData(bounds: any, tileData: any): Promise<void> {
    const key = `map_${JSON.stringify(bounds)}`;
    await this.cacheData(key, tileData, {maxAge: 86400000}); // 24 hours
  }

  /**
   * Get cached map data
   */
  async getCachedMapData(bounds: any): Promise<any | null> {
    const key = `map_${JSON.stringify(bounds)}`;
    return this.getCachedData(key);
  }

  /**
   * Add action to offline queue
   */
  async queueAction(
    type: OfflineAction['type'],
    payload: any
  ): Promise<void> {
    const action: OfflineAction = {
      id: Date.now().toString(),
      type,
      payload,
      timestamp: Date.now(),
      retries: 0,
    };

    this.actionQueue.push(action);
    await this.saveQueue();

    console.log(`Action queued: ${type}`, action.id);

    // Try to process immediately if online
    if (this.isOnline) {
      await this.processQueue();
    }
  }

  /**
   * Process offline action queue
   */
  private async processQueue(): Promise<void> {
    if (!this.isOnline || this.actionQueue.length === 0) {
      return;
    }

    console.log(`Processing ${this.actionQueue.length} queued actions...`);

    const failedActions: OfflineAction[] = [];

    for (const action of this.actionQueue) {
      try {
        await this.executeAction(action);
        console.log(`Action executed successfully: ${action.type}`, action.id);
      } catch (error) {
        console.error(`Error executing action: ${action.type}`, error);
        action.retries++;

        if (action.retries < OfflineService.MAX_RETRIES) {
          failedActions.push(action);
        } else {
          console.error(`Action failed after ${OfflineService.MAX_RETRIES} retries:`, action.id);
        }
      }
    }

    this.actionQueue = failedActions;
    await this.saveQueue();
  }

  /**
   * Execute a single action
   */
  private async executeAction(action: OfflineAction): Promise<void> {
    switch (action.type) {
      case 'booking':
        // TODO: Execute booking API call
        console.log('Executing booking action:', action.payload);
        break;

      case 'favorite':
        // TODO: Execute favorite API call
        console.log('Executing favorite action:', action.payload);
        break;

      case 'search':
        // TODO: Execute search API call
        console.log('Executing search action:', action.payload);
        break;

      case 'update':
        // TODO: Execute update API call
        console.log('Executing update action:', action.payload);
        break;

      default:
        console.warn('Unknown action type:', action.type);
    }
  }

  /**
   * Load action queue from storage
   */
  private async loadQueue(): Promise<void> {
    const queue = await storage.getItem<OfflineAction[]>(
      OfflineService.QUEUE_KEY
    );
    this.actionQueue = queue || [];
  }

  /**
   * Save action queue to storage
   */
  private async saveQueue(): Promise<void> {
    await storage.setItem(OfflineService.QUEUE_KEY, this.actionQueue);
  }

  /**
   * Get pending actions count
   */
  getPendingActionsCount(): number {
    return this.actionQueue.length;
  }

  /**
   * Clear action queue
   */
  async clearQueue(): Promise<void> {
    this.actionQueue = [];
    await this.saveQueue();
  }

  /**
   * Estimate cache size (simplified)
   */
  async estimateCacheSize(): Promise<number> {
    // This is a simplified implementation
    // In a real app, you'd iterate through all cached items
    return 0; // TODO: Implement
  }
}

export const offlineService = new OfflineService();
