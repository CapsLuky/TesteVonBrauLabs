/**
 * Centralized error handling utilities
 * Maps error codes to user-friendly messages
 */
import type { ErrorDetail } from '../models/api-response.model';

/**
 * Mapping of error codes to user-friendly messages
 */
export const ERROR_MESSAGES: Record<string, string> = {
  // Device errors
  DEVICE_NOT_FOUND: 'Device not found',
  DEVICE_ALREADY_EXISTS: 'Device already exists',
  DEVICE_UNAVAILABLE: 'Device unavailable',

  // Command errors
  COMMAND_NOT_FOUND: 'Unknown command',
  COMMAND_EXECUTION_FAILED: 'Command failed',
  COMMAND_TIMEOUT: 'Command timed out',
  MISSING_PARAMETERS: 'Missing parameters',
  INVALID_PARAMETERS: 'Invalid parameters',

  // Authentication errors
  UNAUTHORIZED: 'Invalid credentials',
  SESSION_EXPIRED: 'Session expired',
  ACCESS_DENIED: 'Access denied',

  // Network errors
  NETWORK_ERROR: 'Connection failed',
  TIMEOUT: 'Request timed out',
  SERVER_ERROR: 'Server error',

  // Validation errors
  VALIDATION_ERROR: 'Invalid input',
  INVALID_FORMAT: 'Invalid format',

  // Generic errors
  UNKNOWN: 'Unknown error',
  NOT_FOUND: 'Resource not found',
  BAD_REQUEST: 'Invalid request',
};

/**
 * Get user-friendly error message from error code
 */
export function getErrorMessage(code: string): string {
  return ERROR_MESSAGES[code] || ERROR_MESSAGES['UNKNOWN'];
}

/**
 * Extract error messages from ErrorDetail array
 */
export function extractErrorMessages(errors: ErrorDetail[]): string[] {
  if (!errors || errors.length === 0) {
    return [ERROR_MESSAGES['UNKNOWN']];
  }

  return errors.map((error) => {
    // If error has a message, use it; otherwise map the code
    if (error.message && error.message.trim()) {
      return error.message;
    }
    return getErrorMessage(error.code);
  });
}

/**
 * Get the first error message from ErrorDetail array
 */
export function getFirstErrorMessage(errors: ErrorDetail[]): string {
  const messages = extractErrorMessages(errors);
  return messages[0] || ERROR_MESSAGES['UNKNOWN'];
}

/**
 * Format multiple error messages into a single string
 */
export function formatErrorMessages(errors: ErrorDetail[], separator: string = '\n'): string {
  const messages = extractErrorMessages(errors);
  return messages.join(separator);
}

/**
 * Check if error is authentication-related
 */
export function isAuthError(code: string): boolean {
  return ['UNAUTHORIZED', 'SESSION_EXPIRED', 'ACCESS_DENIED'].includes(code);
}

/**
 * Check if error is network-related
 */
export function isNetworkError(code: string): boolean {
  return ['NETWORK_ERROR', 'TIMEOUT', 'SERVER_ERROR'].includes(code);
}

/**
 * Check if error is retryable
 */
export function isRetryableError(code: string): boolean {
  return isNetworkError(code) || code === 'DEVICE_UNAVAILABLE' || code === 'COMMAND_TIMEOUT';
}

/**
 * Log error for debugging (only in development)
 */
export function logError(context: string, error: unknown): void {
  if (typeof window !== 'undefined' && !window.location.hostname.includes('localhost')) {
    return; // Don't log in production
  }

  console.error(`[${context}]`, error);

  // Log additional details if available
  if (error instanceof Error) {
    console.error('Error name:', error.name);
    console.error('Error message:', error.message);
    console.error('Error stack:', error.stack);
  }
}

/**
 * Create a standardized error object for logging
 */
export interface ErrorLog {
  context: string;
  timestamp: number;
  errorCode?: string;
  errorMessage: string;
  details?: unknown;
}

/**
 * Create error log object
 */
export function createErrorLog(context: string, error: unknown, errorCode?: string): ErrorLog {
  return {
    context,
    timestamp: Date.now(),
    errorCode,
    errorMessage: error instanceof Error ? error.message : String(error),
    details: error,
  };
}
