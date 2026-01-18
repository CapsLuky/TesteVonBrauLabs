/**
 * Generic API response wrapper
 * All API responses follow this structure
 */
export interface ApiResponse<T> {
  isSuccess: boolean;
  value: T | null;
  errors: ErrorDetail[];
}

/**
 * Error detail structure
 */
export interface ErrorDetail {
  code: string;
  message: string;
  metadata?: Record<string, unknown> | null;
}
