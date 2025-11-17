/**
 * Booking related types
 */

import {Itinerary} from './itinerary.types';
import {User} from './auth.types';

export interface Booking {
  id: string;
  userId: string;
  itinerary: Itinerary;
  status: BookingStatus;
  passengers: Passenger[];
  tickets: Ticket[];
  payment: PaymentInfo;
  totalPrice: number;
  currency: string;
  createdAt: string;
  updatedAt: string;
  expiresAt?: string;
}

export type BookingStatus =
  | 'pending'
  | 'confirmed'
  | 'cancelled'
  | 'completed'
  | 'expired'
  | 'refunded';

export interface Passenger {
  id: string;
  type: 'adult' | 'child' | 'senior' | 'student';
  firstName?: string;
  lastName?: string;
  age?: number;
  discountCard?: DiscountCard;
}

export interface DiscountCard {
  type: string;
  number: string;
  validUntil: string;
}

export interface Ticket {
  id: string;
  bookingId: string;
  passengerId: string;
  legIds: string[]; // IDs of legs covered by this ticket
  qrCode: string;
  barcode?: string;
  status: TicketStatus;
  validFrom: string;
  validUntil: string;
  usedAt?: string;
}

export type TicketStatus = 'valid' | 'used' | 'expired' | 'cancelled';

export interface PaymentInfo {
  id: string;
  method: 'card' | 'apple_pay' | 'google_pay' | 'paypal';
  status: PaymentStatus;
  amount: number;
  currency: string;
  transactionId?: string;
  processedAt?: string;
}

export type PaymentStatus = 'pending' | 'completed' | 'failed' | 'refunded';

export interface BookingFilters {
  status?: BookingStatus[];
  dateFrom?: string;
  dateTo?: string;
}
