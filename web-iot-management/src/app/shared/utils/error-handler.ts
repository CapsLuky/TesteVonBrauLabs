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
  DEVICE_NOT_FOUND: 'Dispositivo não encontrado',
  DEVICE_ALREADY_EXISTS: 'Já existe um dispositivo com este identificador',
  DEVICE_UNAVAILABLE: 'Dispositivo temporariamente indisponível',

  // Command errors
  COMMAND_NOT_FOUND: 'Comando não encontrado no dispositivo',
  COMMAND_EXECUTION_FAILED: 'Falha ao executar o comando',
  COMMAND_TIMEOUT: 'O comando demorou muito para executar',
  MISSING_PARAMETERS: 'Parâmetros obrigatórios não fornecidos',
  INVALID_PARAMETERS: 'Parâmetros inválidos fornecidos',

  // Authentication errors
  UNAUTHORIZED: 'Credenciais inválidas',
  SESSION_EXPIRED: 'Sua sessão expirou. Faça login novamente',
  ACCESS_DENIED: 'Você não tem permissão para acessar este recurso',

  // Network errors
  NETWORK_ERROR: 'Erro de conexão. Verifique sua internet',
  TIMEOUT: 'A requisição demorou muito. Tente novamente',
  SERVER_ERROR: 'Erro no servidor. Tente novamente mais tarde',

  // Validation errors
  VALIDATION_ERROR: 'Erro de validação nos dados fornecidos',
  INVALID_FORMAT: 'Formato de dados inválido',

  // Generic errors
  UNKNOWN: 'Erro desconhecido. Tente novamente',
  NOT_FOUND: 'Recurso não encontrado',
  BAD_REQUEST: 'Requisição inválida',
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
export function createErrorLog(
  context: string,
  error: unknown,
  errorCode?: string
): ErrorLog {
  return {
    context,
    timestamp: Date.now(),
    errorCode,
    errorMessage: error instanceof Error ? error.message : String(error),
    details: error,
  };
}
