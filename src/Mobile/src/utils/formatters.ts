/**
 * Formatting utilities
 */

import {format, formatDistance, formatDuration as fnsFormatDuration, intervalToDuration} from 'date-fns';
import {Price} from '@types/itinerary.types';

/**
 * Format duration in seconds to human-readable string
 */
export const formatDuration = (seconds: number): string => {
  const duration = intervalToDuration({start: 0, end: seconds * 1000});
  const parts: string[] = [];

  if (duration.hours) parts.push(`${duration.hours}h`);
  if (duration.minutes) parts.push(`${duration.minutes}m`);

  return parts.join(' ') || '0m';
};

/**
 * Format price
 */
export const formatPrice = (price: Price): string => {
  return new Intl.NumberFormat('fr-FR', {
    style: 'currency',
    currency: price.currency,
  }).format(price.amount);
};

/**
 * Format date
 */
export const formatDate = (date: string | Date, formatStr: string = 'PPP'): string => {
  return format(new Date(date), formatStr);
};

/**
 * Format distance (meters to km or m)
 */
export const formatDistance = (meters: number): string => {
  if (meters >= 1000) {
    return `${(meters / 1000).toFixed(1)} km`;
  }
  return `${Math.round(meters)} m`;
};

/**
 * Format time
 */
export const formatTime = (date: string | Date): string => {
  return format(new Date(date), 'HH:mm');
};

/**
 * Format relative time
 */
export const formatRelativeTime = (date: string | Date): string => {
  return formatDistance(new Date(date), new Date(), {addSuffix: true});
};
