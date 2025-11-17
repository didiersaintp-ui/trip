/**
 * Transport mode related types
 */

import {TransportMode} from './user.types';

export interface TransportModeConfig {
  mode: TransportMode;
  label: string;
  icon: string;
  color: string;
  enabled: boolean;
}

export interface VehicleInfo {
  id: string;
  type: TransportMode;
  licensePlate?: string;
  make?: string;
  model?: string;
  color?: string;
  capacity?: number;
}

export interface OperatorInfo {
  id: string;
  name: string;
  logo?: string;
  contactPhone?: string;
  website?: string;
}
