import { CommandDescription } from './command.model';

/**
 * Device model representing an IoT device
 */
export interface Device {
  available?: boolean;
  simulated?: boolean;
  location?: string;
  category?: string;
  identifier: string;
  description: string;
  manufacturer: string;
  url: string;
  commands: CommandDescription[];
}

/**
 * Device list response containing array of device identifiers
 */
export interface DeviceList {
  identifiers: string[];
  summaries?: Device[];
}
