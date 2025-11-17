/**
 * Notification Service
 * Handle push notifications with Firebase Cloud Messaging
 * Features: Deep linking, topics, local notifications, badge management
 */

import messaging, {FirebaseMessagingTypes} from '@react-native-firebase/messaging';
import {Platform} from 'react-native';
import notifee, {AndroidImportance, AndroidStyle} from '@notifee/react-native';
import {navigationRef} from '@navigation/RootNavigator';

export interface NotificationData {
  type: 'delay' | 'platform_change' | 'alternative_route' | 'reminder' | 'crowding' | 'general';
  screen?: string;
  params?: Record<string, any>;
  title?: string;
  body?: string;
  priority?: 'high' | 'low';
}

class NotificationService {
  private badgeCount = 0;
  private subscribedTopics: Set<string> = new Set();

  /**
   * Initialize notification service
   */
  async initialize() {
    await this.requestPermission();
    await this.registerFCMToken();
    await this.createNotificationChannels();
    this.setupNotificationListeners();
    this.setupForegroundHandler();
    await this.loadBadgeCount();
  }

  /**
   * Request notification permission
   */
  async requestPermission(): Promise<boolean> {
    const authStatus = await messaging().requestPermission();
    const enabled =
      authStatus === messaging.AuthorizationStatus.AUTHORIZED ||
      authStatus === messaging.AuthorizationStatus.PROVISIONAL;

    if (!enabled) {
      console.warn('Notification permission denied');
    }

    return enabled;
  }

  /**
   * Register FCM token and send to backend
   */
  async registerFCMToken(): Promise<string | null> {
    try {
      const token = await messaging().getToken();
      console.log('FCM Token:', token);

      // TODO: Send token to backend
      // await api.registerFCMToken(token);

      return token;
    } catch (error) {
      console.error('Error getting FCM token:', error);
      return null;
    }
  }

  /**
   * Create notification channels (Android)
   */
  async createNotificationChannels() {
    if (Platform.OS === 'android') {
      await notifee.createChannel({
        id: 'delays',
        name: 'Delays & Disruptions',
        importance: AndroidImportance.HIGH,
        sound: 'default',
      });

      await notifee.createChannel({
        id: 'reminders',
        name: 'Journey Reminders',
        importance: AndroidImportance.DEFAULT,
        sound: 'default',
      });

      await notifee.createChannel({
        id: 'general',
        name: 'General Notifications',
        importance: AndroidImportance.LOW,
      });
    }
  }

  /**
   * Setup notification listeners
   */
  setupNotificationListeners() {
    // Background message handler
    messaging().setBackgroundMessageHandler(async remoteMessage => {
      console.log('Background notification:', remoteMessage);
      await this.handleBackgroundNotification(remoteMessage);
    });

    // Notification opened app from background
    messaging().onNotificationOpenedApp(remoteMessage => {
      console.log('Notification opened app:', remoteMessage);
      this.handleNotificationPress(remoteMessage.data);
    });

    // Notification opened app from quit state
    messaging()
      .getInitialNotification()
      .then(remoteMessage => {
        if (remoteMessage) {
          console.log('Notification opened app from quit state:', remoteMessage);
          this.handleNotificationPress(remoteMessage.data);
        }
      });

    // Handle foreground notification press
    notifee.onForegroundEvent(async ({type, detail}) => {
      if (type === 1) { // PRESS
        this.handleNotificationPress(detail.notification?.data);
      }
    });

    // Handle background notification press
    notifee.onBackgroundEvent(async ({type, detail}) => {
      if (type === 1) { // PRESS
        this.handleNotificationPress(detail.notification?.data);
      }
    });
  }

  /**
   * Setup foreground message handler
   */
  setupForegroundHandler() {
    messaging().onMessage(async remoteMessage => {
      console.log('Foreground notification:', remoteMessage);

      // Display notification even in foreground
      await this.displayLocalNotification({
        title: remoteMessage.notification?.title || 'Notification',
        body: remoteMessage.notification?.body || '',
        data: remoteMessage.data,
      });

      this.incrementBadge();
    });
  }

  /**
   * Display local notification
   */
  async displayLocalNotification(notification: {
    title: string;
    body: string;
    data?: Record<string, any>;
  }) {
    const {title, body, data} = notification;
    const type = (data?.type as string) || 'general';

    const channelId = this.getChannelId(type);

    await notifee.displayNotification({
      title,
      body,
      data,
      android: {
        channelId,
        importance: type === 'delay' || type === 'platform_change'
          ? AndroidImportance.HIGH
          : AndroidImportance.DEFAULT,
        pressAction: {
          id: 'default',
        },
        sound: 'default',
        vibrationPattern: [300, 500],
      },
      ios: {
        sound: 'default',
        criticalVolume: type === 'delay' || type === 'platform_change' ? 1.0 : undefined,
      },
    });
  }

  /**
   * Schedule local notification
   */
  async scheduleNotification(
    notification: {
      title: string;
      body: string;
      data?: Record<string, any>;
    },
    triggerAt: Date
  ) {
    const {title, body, data} = notification;
    const type = (data?.type as string) || 'general';
    const channelId = this.getChannelId(type);

    await notifee.createTriggerNotification(
      {
        title,
        body,
        data,
        android: {
          channelId,
        },
        ios: {
          sound: 'default',
        },
      },
      {
        type: 1, // TimestampTrigger
        timestamp: triggerAt.getTime(),
      }
    );
  }

  /**
   * Handle background notification
   */
  private async handleBackgroundNotification(
    remoteMessage: FirebaseMessagingTypes.RemoteMessage
  ) {
    const data = remoteMessage.data as NotificationData;

    // Handle silent notifications for data sync
    if (data.type === 'general' && data.priority === 'low') {
      // Trigger background sync
      console.log('Silent notification for background sync');
      return;
    }

    // Display notification
    await this.displayLocalNotification({
      title: remoteMessage.notification?.title || data.title || 'Update',
      body: remoteMessage.notification?.body || data.body || '',
      data: remoteMessage.data,
    });
  }

  /**
   * Handle notification press (deep linking)
   */
  private handleNotificationPress(data?: Record<string, any>) {
    if (!data) return;

    const notificationData = data as NotificationData;

    // Decrement badge
    this.decrementBadge();

    // Navigate based on type
    switch (notificationData.type) {
      case 'delay':
      case 'platform_change':
      case 'alternative_route':
        // Navigate to journey details or alternative routes
        if (notificationData.screen && navigationRef.current) {
          navigationRef.current.navigate(
            notificationData.screen as never,
            notificationData.params as never
          );
        }
        break;

      case 'reminder':
        // Navigate to booking details
        if (notificationData.params?.bookingId && navigationRef.current) {
          navigationRef.current.navigate('BookingDetail' as never, {
            bookingId: notificationData.params.bookingId,
          } as never);
        }
        break;

      case 'crowding':
        // Show crowding information
        console.log('Crowding notification pressed');
        break;

      default:
        console.log('Unknown notification type:', notificationData.type);
    }
  }

  /**
   * Subscribe to topic
   */
  async subscribeToTopic(topic: string): Promise<void> {
    try {
      await messaging().subscribeToTopic(topic);
      this.subscribedTopics.add(topic);
      console.log(`Subscribed to topic: ${topic}`);
    } catch (error) {
      console.error(`Error subscribing to topic ${topic}:`, error);
    }
  }

  /**
   * Unsubscribe from topic
   */
  async unsubscribeFromTopic(topic: string): Promise<void> {
    try {
      await messaging().unsubscribeFromTopic(topic);
      this.subscribedTopics.delete(topic);
      console.log(`Unsubscribed from topic: ${topic}`);
    } catch (error) {
      console.error(`Error unsubscribing from topic ${topic}:`, error);
    }
  }

  /**
   * Subscribe to line notifications
   */
  async subscribeToLine(lineId: string): Promise<void> {
    await this.subscribeToTopic(`line_${lineId}`);
  }

  /**
   * Unsubscribe from line notifications
   */
  async unsubscribeFromLine(lineId: string): Promise<void> {
    await this.unsubscribeFromTopic(`line_${lineId}`);
  }

  /**
   * Subscribe to stop notifications
   */
  async subscribeToStop(stopId: string): Promise<void> {
    await this.subscribeToTopic(`stop_${stopId}`);
  }

  /**
   * Unsubscribe from stop notifications
   */
  async unsubscribeFromStop(stopId: string): Promise<void> {
    await this.unsubscribeFromTopic(`stop_${stopId}`);
  }

  /**
   * Schedule journey reminder
   */
  async scheduleJourneyReminder(
    bookingId: string,
    departureTime: Date,
    minutesBefore: number = 30
  ): Promise<void> {
    const reminderTime = new Date(departureTime.getTime() - minutesBefore * 60000);

    if (reminderTime.getTime() > Date.now()) {
      await this.scheduleNotification(
        {
          title: 'Journey Reminder',
          body: `Your journey departs in ${minutesBefore} minutes`,
          data: {
            type: 'reminder',
            screen: 'BookingDetail',
            params: {bookingId},
          },
        },
        reminderTime
      );
    }
  }

  /**
   * Cancel all scheduled notifications
   */
  async cancelAllScheduled(): Promise<void> {
    await notifee.cancelAllNotifications();
  }

  /**
   * Get channel ID based on notification type
   */
  private getChannelId(type: string): string {
    switch (type) {
      case 'delay':
      case 'platform_change':
      case 'alternative_route':
        return 'delays';
      case 'reminder':
        return 'reminders';
      default:
        return 'general';
    }
  }

  /**
   * Increment badge count
   */
  async incrementBadge(): Promise<void> {
    this.badgeCount++;
    await this.updateBadge();
  }

  /**
   * Decrement badge count
   */
  async decrementBadge(): Promise<void> {
    this.badgeCount = Math.max(0, this.badgeCount - 1);
    await this.updateBadge();
  }

  /**
   * Reset badge count
   */
  async resetBadge(): Promise<void> {
    this.badgeCount = 0;
    await this.updateBadge();
  }

  /**
   * Update badge on app icon
   */
  private async updateBadge(): Promise<void> {
    await notifee.setBadgeCount(this.badgeCount);
    // TODO: Save badge count to storage
  }

  /**
   * Load badge count from storage
   */
  private async loadBadgeCount(): Promise<void> {
    // TODO: Load from storage
    this.badgeCount = 0;
    await this.updateBadge();
  }

  /**
   * Get badge count
   */
  getBadgeCount(): number {
    return this.badgeCount;
  }
}

export const notificationService = new NotificationService();
