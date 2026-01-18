import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { AuthService } from '../services/auth.service';

/**
 * Functional guard that protects routes requiring authentication.
 *
 * Checks the authentication state from AuthService and redirects
 * unauthenticated users to the login page while preserving the
 * original URL for post-login redirect.
 *
 * @param route - The activated route snapshot
 * @param state - The router state snapshot
 * @returns boolean | UrlTree - true if authenticated, UrlTree redirect to login if not
 *
 * @example
 * // In route configuration:
 * {
 *   path: 'devices',
 *   component: DeviceListComponent,
 *   canActivate: [authGuard]
 * }
 */
export const authGuard: CanActivateFn = (route, state): boolean | UrlTree => {
  const authService = inject(AuthService);
  const router = inject(Router);

  // Check authentication state from signal
  if (authService.isAuthenticated()) {
    return true;
  }

  // Preserve the original URL for redirect after login
  // The returnUrl query parameter will be used by LoginComponent
  return router.createUrlTree(['/login'], {
    queryParams: { returnUrl: state.url }
  });
};

/**
 * Functional guard that prevents authenticated users from accessing login page.
 * Redirects authenticated users to the devices page.
 *
 * @param route - The activated route snapshot
 * @param state - The router state snapshot
 * @returns boolean | UrlTree - true if not authenticated, UrlTree redirect to devices if authenticated
 *
 * @example
 * // In route configuration:
 * {
 *   path: 'login',
 *   component: LoginComponent,
 *   canActivate: [loginGuard]
 * }
 */
export const loginGuard: CanActivateFn = (route, state): boolean | UrlTree => {
  const authService = inject(AuthService);
  const router = inject(Router);

  // If already authenticated, redirect to devices page
  if (authService.isAuthenticated()) {
    return router.createUrlTree(['/devices']);
  }

  // Allow access to login page
  return true;
};
