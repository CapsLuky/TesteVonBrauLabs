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
  executionTimeMs?: number;
  data?: { value: number | string; unit: string; simulated: boolean; timestamp: string };
  response: string;
  error: string | null;
}
