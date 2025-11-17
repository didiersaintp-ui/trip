/**
 * History Service
 * Track journey history and generate statistics
 */

import {storage} from '@services/storage/asyncStorage';
import {Itinerary} from '@types/itinerary.types';
import {Booking} from '@types/booking.types';

export interface JourneyRecord {
  id: string;
  itinerary: Itinerary;
  booking?: Booking;
  completedAt: number;
  distance: number; // meters
  duration: number; // seconds
  emissions: number; // grams CO2
  cost: number;
  modes: string[];
}

export interface Statistics {
  totalJourneys: number;
  totalDistance: number; // kilometers
  totalDuration: number; // hours
  totalEmissions: number; // kg CO2
  totalCost: number;
  caloriesBurned: number; // estimated from walking
  mostUsedMode: string;
  averageDistance: number;
  averageDuration: number;
  co2Saved: number; // vs. car alternative
}

export interface MonthlyStats {
  year: number;
  month: number;
  journeys: number;
  distance: number;
  duration: number;
  emissions: number;
  cost: number;
}

class HistoryService {
  private static STORAGE_KEY = 'journey_history';
  private static MAX_RECORDS = 500; // Keep last 500 journeys
  private records: JourneyRecord[] = [];

  /**
   * Initialize history service
   */
  async initialize(): Promise<void> {
    const saved = await storage.getItem<JourneyRecord[]>(
      HistoryService.STORAGE_KEY
    );
    if (saved) {
      this.records = saved;
    }
  }

  /**
   * Add a journey to history
   */
  async addJourney(
    itinerary: Itinerary,
    booking?: Booking
  ): Promise<JourneyRecord> {
    const record: JourneyRecord = {
      id: Date.now().toString(),
      itinerary,
      booking,
      completedAt: Date.now(),
      distance: itinerary.distance,
      duration: itinerary.duration,
      emissions: itinerary.emissions,
      cost: booking?.totalAmount || itinerary.price.amount,
      modes: [...new Set(itinerary.legs.map((leg) => leg.mode))],
    };

    this.records.unshift(record); // Add to beginning

    // Keep only last MAX_RECORDS
    if (this.records.length > HistoryService.MAX_RECORDS) {
      this.records = this.records.slice(0, HistoryService.MAX_RECORDS);
    }

    await this.save();
    return record;
  }

  /**
   * Get all journey records
   */
  getRecords(limit?: number): JourneyRecord[] {
    return limit ? this.records.slice(0, limit) : [...this.records];
  }

  /**
   * Get records by date range
   */
  getRecordsByDateRange(
    startDate: Date,
    endDate: Date
  ): JourneyRecord[] {
    const start = startDate.getTime();
    const end = endDate.getTime();
    return this.records.filter(
      (record) => record.completedAt >= start && record.completedAt <= end
    );
  }

  /**
   * Get overall statistics
   */
  getStatistics(): Statistics {
    if (this.records.length === 0) {
      return {
        totalJourneys: 0,
        totalDistance: 0,
        totalDuration: 0,
        totalEmissions: 0,
        totalCost: 0,
        caloriesBurned: 0,
        mostUsedMode: 'N/A',
        averageDistance: 0,
        averageDuration: 0,
        co2Saved: 0,
      };
    }

    const totalDistance = this.records.reduce(
      (sum, r) => sum + r.distance,
      0
    );
    const totalDuration = this.records.reduce(
      (sum, r) => sum + r.duration,
      0
    );
    const totalEmissions = this.records.reduce(
      (sum, r) => sum + r.emissions,
      0
    );
    const totalCost = this.records.reduce((sum, r) => sum + r.cost, 0);

    // Calculate walking distance for calorie estimation
    const walkingDistance = this.records.reduce((sum, record) => {
      const walkingLegs = record.itinerary.legs.filter(
        (leg) => leg.mode === 'WALK'
      );
      return (
        sum +
        walkingLegs.reduce((legSum, leg) => legSum + leg.distance, 0)
      );
    }, 0);

    // Estimate calories burned (approx. 0.05 kcal per meter walked)
    const caloriesBurned = Math.round(walkingDistance * 0.05);

    // Find most used mode
    const modeCount: Record<string, number> = {};
    this.records.forEach((record) => {
      record.modes.forEach((mode) => {
        modeCount[mode] = (modeCount[mode] || 0) + 1;
      });
    });
    const mostUsedMode =
      Object.keys(modeCount).reduce((a, b) =>
        modeCount[a] > modeCount[b] ? a : b
      ) || 'N/A';

    // Calculate CO2 saved vs. car (avg 120g/km)
    const carEmissions = (totalDistance / 1000) * 120;
    const co2Saved = Math.max(0, carEmissions - totalEmissions);

    return {
      totalJourneys: this.records.length,
      totalDistance: totalDistance / 1000, // km
      totalDuration: totalDuration / 3600, // hours
      totalEmissions: totalEmissions / 1000, // kg
      totalCost,
      caloriesBurned,
      mostUsedMode,
      averageDistance: totalDistance / this.records.length / 1000, // km
      averageDuration: totalDuration / this.records.length / 60, // minutes
      co2Saved: co2Saved / 1000, // kg
    };
  }

  /**
   * Get monthly statistics
   */
  getMonthlyStatistics(limit: number = 12): MonthlyStats[] {
    const monthlyData: Map<string, MonthlyStats> = new Map();

    this.records.forEach((record) => {
      const date = new Date(record.completedAt);
      const year = date.getFullYear();
      const month = date.getMonth() + 1;
      const key = `${year}-${month}`;

      if (!monthlyData.has(key)) {
        monthlyData.set(key, {
          year,
          month,
          journeys: 0,
          distance: 0,
          duration: 0,
          emissions: 0,
          cost: 0,
        });
      }

      const stats = monthlyData.get(key)!;
      stats.journeys++;
      stats.distance += record.distance / 1000; // km
      stats.duration += record.duration / 3600; // hours
      stats.emissions += record.emissions / 1000; // kg
      stats.cost += record.cost;
    });

    return Array.from(monthlyData.values())
      .sort((a, b) => {
        if (a.year !== b.year) return b.year - a.year;
        return b.month - a.month;
      })
      .slice(0, limit);
  }

  /**
   * Get statistics by mode
   */
  getStatisticsByMode(): Record<string, {
    journeys: number;
    distance: number;
    emissions: number;
  }> {
    const modeStats: Record<string, {
      journeys: number;
      distance: number;
      emissions: number;
    }> = {};

    this.records.forEach((record) => {
      record.itinerary.legs.forEach((leg) => {
        if (!modeStats[leg.mode]) {
          modeStats[leg.mode] = {
            journeys: 0,
            distance: 0,
            emissions: 0,
          };
        }

        modeStats[leg.mode].journeys++;
        modeStats[leg.mode].distance += leg.distance / 1000; // km
        // Proportional emissions for this leg
        const legEmissions =
          (leg.distance / record.distance) * record.emissions;
        modeStats[leg.mode].emissions += legEmissions / 1000; // kg
      });
    });

    return modeStats;
  }

  /**
   * Export history as CSV
   */
  exportToCSV(): string {
    const headers = [
      'Date',
      'Origin',
      'Destination',
      'Distance (km)',
      'Duration (min)',
      'Cost',
      'Emissions (g CO2)',
      'Modes',
    ].join(',');

    const rows = this.records.map((record) => {
      const date = new Date(record.completedAt).toISOString();
      const origin = record.itinerary.origin.name;
      const destination = record.itinerary.destination.name;
      const distance = (record.distance / 1000).toFixed(2);
      const duration = (record.duration / 60).toFixed(0);
      const cost = record.cost.toFixed(2);
      const emissions = record.emissions.toFixed(0);
      const modes = record.modes.join(';');

      return [
        date,
        origin,
        destination,
        distance,
        duration,
        cost,
        emissions,
        modes,
      ].join(',');
    });

    return [headers, ...rows].join('\n');
  }

  /**
   * Clear all history
   */
  async clear(): Promise<void> {
    this.records = [];
    await this.save();
  }

  /**
   * Save history to storage
   */
  private async save(): Promise<void> {
    await storage.setItem(HistoryService.STORAGE_KEY, this.records);
  }
}

export const historyService = new HistoryService();
