import { Routes } from '@angular/router';
import { authGuard, loginGuard } from './core/guards/auth.guard';

/**
 * Main application routes with lazy loading
 * - Login route protected by loginGuard (redirects authenticated users to /devices)
 * - Devices route protected by authGuard (redirects unauthenticated users to /login)
 */
export const routes: Routes = [
  {
    path: '',
    redirectTo: '/devices',
    pathMatch: 'full'
  },
  {
    path: 'login',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.authRoutes)
  },
  {
    path: 'devices',
    loadChildren: () => import('./features/devices/devices.routes').then(m => m.devicesRoutes),
    canActivate: [authGuard]
  },
  {
    path: '**',
    redirectTo: '/devices'
  }
];
