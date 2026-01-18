/**
 * Command execution request payload
 */
export interface CommandExecutionRequest {
  deviceId: string;
  command: string;
  parameters: Record<string, string>;
}

/**
 * Command execution result response
 */
export interface CommandExecutionResult {
  success: boolean;
  response: string;
  error: string | null;
}
