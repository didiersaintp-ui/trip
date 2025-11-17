/**
 * Notification related types
 */

export interface Notification {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  data?: Record<string, any>;
  read: boolean;
  createdAt: string;
}

export type NotificationType =
  | 'booking_confirmed'
  | 'booking_reminder'
  | 'trip_delay'
  | 'trip_cancellation'
  | 'platform_change'
  | 'promotion'
  | 'system';

export interface PushNotificationPayload {
  title: string;
  body: string;
  data?: Record<string, any>;
}
