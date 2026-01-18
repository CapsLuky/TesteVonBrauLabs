import { Routes } from '@angular/router';
import { LoginComponent } from './login/login.component';
import { loginGuard } from '../../core/guards/auth.guard';

/**
 * Authentication feature routes
 * Protected by loginGuard to prevent authenticated users from accessing login page
 */
export const authRoutes: Routes = [
  {
    path: '',
    component: LoginComponent,
    canActivate: [loginGuard]
  }
];
