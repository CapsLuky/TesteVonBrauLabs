/**
 * Command description with metadata
 */
export interface CommandDescription {
  name: string;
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
  name: string;
  description: string;
}
