/**
 * Command description with metadata
 */
export interface CommandDescription {
  name?: string;
  operation?: string;
  description: string;
  command: Command;
}

/**
 * Command structure with command string and parameters
 */
export interface Command {
  commandString: string;
  parameters: Parameter[];
}

/**
 * Parameter definition for a command
 */
export interface Parameter {
  type?: string;
  options?: string[];
  minimum?: number;
  maximum?: number;
  required?: boolean;
  name: string;
  description: string;
}
