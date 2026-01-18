import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { NotificationService } from '../services/notification.service';
import { logError, getFirstErrorMessage } from '../../shared/utils/error-handler';
import type { ApiResponse } from '../../shared/models/api-response.model';

/**
 * HTTP interceptor that adds authentication headers and handles HTTP errors globally.
 *
 * Responsibilities:
 * - Adds Authorization header with JWT Bearer token
 * - Intercepts and handles HTTP errors (401, 404, 500, network errors)
 * - Redirects to login on 401 Unauthorized
 * - Displays user-friendly error notifications
 *
 * @param req - The outgoing HTTP request
 * @param next - The next handler in the interceptor chain
 * @returns Observable of the HTTP event stream
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const notificationService = inject(NotificationService);

  // Clone request and add Authorization header if token exists
  const authHeader = authService.getAuthHeader();

  const modifiedReq = authHeader
    ? req.clone({
        setHeaders: {
          'Authorization': authHeader
        }
      })
    : req;

  // Pass the modified request to the next handler and handle errors
  return next(modifiedReq).pipe(
    catchError((error: HttpErrorResponse) => {
      let errorMessage = 'Ocorreu um erro. Tente novamente.';
      let apiResponse: ApiResponse<unknown> | null = null;

      // Handle different types of HTTP errors
      if (error.error instanceof ErrorEvent) {
        // Client-side or network error
        logError('AuthInterceptor - Network Error', error.error);
        errorMessage = 'Erro de conexão. Verifique sua internet.';
      } else {
        // Server-side error
        logError(`AuthInterceptor - HTTP ${error.status}`, error);

        // Try to extract error message from ApiResponse structure
        if (error.error && typeof error.error === 'object') {
          apiResponse = error.error as ApiResponse<unknown>;
          if (apiResponse.errors && apiResponse.errors.length > 0) {
            errorMessage = getFirstErrorMessage(apiResponse.errors);
          }
        }

        switch (error.status) {
          case 401:
            // Unauthorized - redirect to login
            errorMessage = 'Sessão expirada. Faça login novamente.';
            notificationService.error(errorMessage);
            authService.logout();
            router.navigate(['/login']);
            return throwError(() => error);

          case 404:
            // Not Found
            if (!apiResponse?.errors?.length) {
              errorMessage = 'Recurso não encontrado.';
            }
            break;

          case 500:
            // Internal Server Error
            if (!apiResponse?.errors?.length) {
              errorMessage = 'Erro no servidor. Tente novamente mais tarde.';
            }
            break;

          case 0:
            // Network error (status 0 typically means network failure)
            errorMessage = 'Erro de conexão. Verifique sua internet.';
            break;

          default:
            // Use extracted error message or default
            break;
        }
      }

      // Display error notification
      notificationService.error(errorMessage);

      // Re-throw the error so it can be handled by the calling code if needed
      return throwError(() => error);
    })
  );
};
