/**
 * Guidance Service
 * Real-time navigation and turn-by-turn guidance
 */

import {Vibration} from 'react-native';
import {locationService, Location} from '../location/LocationService';
import {notificationService} from '../../features/notifications/NotificationService';
import {Itinerary, Leg} from '@types/itinerary.types';

export interface GuidanceStep {
  id: string;
  legId: string;
  instruction: string;
  distance: number;
  location: {
    latitude: number;
    longitude: number;
  };
  type: 'walk' | 'board' | 'alight' | 'transfer' | 'arrive';
  completed: boolean;
}

export interface GuidanceState {
  isActive: boolean;
  itinerary: Itinerary | null;
  currentStepIndex: number;
  steps: GuidanceStep[];
  deviation: boolean;
  eta: number | null;
}

class GuidanceService {
  private state: GuidanceState = {
    isActive: false,
    itinerary: null,
    currentStepIndex: 0,
    steps: [],
    deviation: false,
    eta: null,
  };

  private locationUnsubscribe: (() => void) | null = null;
  private stateCallbacks: Set<(state: GuidanceState) => void> = new Set();

  /**
   * Start guidance for an itinerary
   */
  async startGuidance(itinerary: Itinerary): Promise<boolean> {
    try {
      // Check location permission
      const hasPermission = await locationService.hasPermission();
      if (!hasPermission) {
        const granted = await locationService.requestPermission();
        if (!granted) {
          return false;
        }
      }

      // Generate guidance steps from itinerary
      const steps = this.generateGuidanceSteps(itinerary);

      // Initialize state
      this.state = {
        isActive: true,
        itinerary,
        currentStepIndex: 0,
        steps,
        deviation: false,
        eta: null,
      };

      // Start location tracking with high accuracy
      locationService.startTracking({
        highAccuracy: true,
        distanceFilter: 5,
        interval: 3000,
      });

      // Subscribe to location updates
      this.locationUnsubscribe = locationService.subscribeToLocationUpdates(
        this.onLocationUpdate.bind(this)
      );

      // Set up geofences for each step
      this.setupGeofences();

      // Notify initial state
      this.notifyStateChange();

      // Send initial notification
      await this.sendGuidanceNotification(
        'Navigation started',
        steps[0].instruction
      );

      return true;
    } catch (error) {
      console.error('Error starting guidance:', error);
      return false;
    }
  }

  /**
   * Stop guidance
   */
  stopGuidance() {
    if (this.locationUnsubscribe) {
      this.locationUnsubscribe();
      this.locationUnsubscribe = null;
    }

    locationService.stopTracking();
    locationService.clearGeofences();

    this.state = {
      isActive: false,
      itinerary: null,
      currentStepIndex: 0,
      steps: [],
      deviation: false,
      eta: null,
    };

    this.notifyStateChange();
  }

  /**
   * Generate guidance steps from itinerary
   */
  private generateGuidanceSteps(itinerary: Itinerary): GuidanceStep[] {
    const steps: GuidanceStep[] = [];

    itinerary.legs.forEach((leg, legIndex) => {
      // Start of leg
      if (leg.mode === 'WALK') {
        steps.push({
          id: `${leg.id}-start`,
          legId: leg.id,
          instruction: `Walk ${Math.round(leg.distance)}m to ${leg.to.name}`,
          distance: leg.distance,
          location: {
            latitude: leg.from.latitude,
            longitude: leg.from.longitude,
          },
          type: 'walk',
          completed: false,
        });
      } else {
        // Board transit
        steps.push({
          id: `${leg.id}-board`,
          legId: leg.id,
          instruction: `Board ${leg.mode} ${leg.routeShortName || ''} at ${
            leg.from.name
          }`,
          distance: 0,
          location: {
            latitude: leg.from.latitude,
            longitude: leg.from.longitude,
          },
          type: 'board',
          completed: false,
        });

        // Alight transit
        steps.push({
          id: `${leg.id}-alight`,
          legId: leg.id,
          instruction: `Alight at ${leg.to.name}`,
          distance: 0,
          location: {
            latitude: leg.to.latitude,
            longitude: leg.to.longitude,
          },
          type: 'alight',
          completed: false,
        });
      }

      // Transfer to next leg
      if (legIndex < itinerary.legs.length - 1) {
        const nextLeg = itinerary.legs[legIndex + 1];
        const transferDistance = locationService.calculateDistance(
          leg.to.latitude,
          leg.to.longitude,
          nextLeg.from.latitude,
          nextLeg.from.longitude
        );

        if (transferDistance > 10) {
          steps.push({
            id: `transfer-${legIndex}`,
            legId: leg.id,
            instruction: `Transfer to ${nextLeg.mode}`,
            distance: transferDistance,
            location: {
              latitude: nextLeg.from.latitude,
              longitude: nextLeg.from.longitude,
            },
            type: 'transfer',
            completed: false,
          });
        }
      }
    });

    // Arrival
    const lastLeg = itinerary.legs[itinerary.legs.length - 1];
    steps.push({
      id: 'arrival',
      legId: lastLeg.id,
      instruction: `Arrive at ${lastLeg.to.name}`,
      distance: 0,
      location: {
        latitude: lastLeg.to.latitude,
        longitude: lastLeg.to.longitude,
      },
      type: 'arrive',
      completed: false,
    });

    return steps;
  }

  /**
   * Set up geofences for guidance steps
   */
  private setupGeofences() {
    locationService.clearGeofences();

    this.state.steps.forEach((step, index) => {
      locationService.addGeofence({
        id: step.id,
        latitude: step.location.latitude,
        longitude: step.location.longitude,
        radius: step.type === 'walk' ? 20 : 50, // meters
        onEnter: () => this.onStepReached(index),
      });
    });
  }

  /**
   * Handle location update
   */
  private async onLocationUpdate(location: Location) {
    if (!this.state.isActive || !this.state.itinerary) {
      return;
    }

    const currentStep = this.state.steps[this.state.currentStepIndex];
    if (!currentStep) {
      return;
    }

    // Calculate distance to current step
    const distanceToStep = locationService.calculateDistance(
      location.latitude,
      location.longitude,
      currentStep.location.latitude,
      currentStep.location.longitude
    );

    // Check for deviation (more than 100m off course)
    const isDeviated = distanceToStep > 100;
    if (isDeviated !== this.state.deviation) {
      this.state.deviation = isDeviated;
      if (isDeviated) {
        await this.sendGuidanceNotification(
          'Route Deviation',
          'You have deviated from the planned route'
        );
        Vibration.vibrate([0, 200, 100, 200]);
      }
    }

    // Calculate ETA to destination
    const destination =
      this.state.steps[this.state.steps.length - 1].location;
    this.state.eta = locationService.calculateETA(
      destination.latitude,
      destination.longitude
    );

    this.notifyStateChange();
  }

  /**
   * Handle step reached
   */
  private async onStepReached(stepIndex: number) {
    if (stepIndex !== this.state.currentStepIndex) {
      return;
    }

    // Mark current step as completed
    this.state.steps[stepIndex].completed = true;

    // Move to next step
    const nextIndex = stepIndex + 1;
    if (nextIndex < this.state.steps.length) {
      this.state.currentStepIndex = nextIndex;
      const nextStep = this.state.steps[nextIndex];

      // Notify user
      await this.sendGuidanceNotification('Next Step', nextStep.instruction);
      Vibration.vibrate([0, 100]);

      this.notifyStateChange();
    } else {
      // Journey completed
      await this.sendGuidanceNotification(
        'Arrival',
        'You have reached your destination'
      );
      Vibration.vibrate([0, 100, 50, 100, 50, 100]);
      this.stopGuidance();
    }
  }

  /**
   * Send guidance notification
   */
  private async sendGuidanceNotification(title: string, body: string) {
    // Use notification service to show notification
    console.log('Guidance notification:', title, body);
    // TODO: Implement local notification
  }

  /**
   * Subscribe to guidance state changes
   */
  subscribeToStateChanges(
    callback: (state: GuidanceState) => void
  ): () => void {
    this.stateCallbacks.add(callback);
    // Immediately notify with current state
    callback(this.state);
    return () => {
      this.stateCallbacks.delete(callback);
    };
  }

  /**
   * Notify all subscribers of state change
   */
  private notifyStateChange() {
    this.stateCallbacks.forEach((callback) => callback(this.state));
  }

  /**
   * Get current guidance state
   */
  getState(): GuidanceState {
    return {...this.state};
  }

  /**
   * Report a problem
   */
  async reportProblem(
    type: 'delay' | 'crowded' | 'closed' | 'other',
    description?: string
  ) {
    console.log('Problem reported:', type, description);
    // TODO: Send to backend
    await this.sendGuidanceNotification(
      'Problem Reported',
      'Thank you for your feedback'
    );
  }
}

export const guidanceService = new GuidanceService();
