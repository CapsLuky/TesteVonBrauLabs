import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private user = signal<string | null>(null);
  private authenticated = signal(false);
  private timer?: ReturnType<typeof setTimeout>;
  readonly currentUser = this.user.asReadonly();
  readonly isAuthenticated = this.authenticated.asReadonly();

  constructor() {
    this.restore();
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  login(username: string, password: string) {
    return this.http.post<{ token: string }>('/api/auth/login', { username, password }).pipe(
      map(({ token }) => {
        sessionStorage.setItem('jwt_token', token);
        sessionStorage.setItem('current_user', username);
        return this.restore();
      }),
      catchError(() => {
        this.logout();
        return of(false);
      }),
    );
  }

  getToken() {
    return sessionStorage.getItem('jwt_token');
  }

  getAuthHeader() {
    return this.restore() ? 'Bearer ' + this.getToken() : '';
  }

  private restore() {
    clearTimeout(this.timer);
    const user = sessionStorage.getItem('current_user');
    const payload = this.getToken()?.split('.')[1];
    try {
      const { exp } = JSON.parse(atob((payload ?? '').replace(/-/g, '+').replace(/_/g, '/')));
      const remaining = exp * 1000 - Date.now();
      if (user && Number.isFinite(remaining) && remaining > 0) {
        this.user.set(user);
        this.authenticated.set(true);
        this.timer = setTimeout(() => {
          this.logout();
          this.router.navigate(['/login']);
        }, remaining);
        return true;
      }
    } catch {
      /* Missing or malformed local session */
    }
    this.logout();
    return false;
  }

  logout() {
    clearTimeout(this.timer);
    this.user.set(null);
    this.authenticated.set(false);
    for (const key of ['jwt_token', 'current_user', 'auth_state']) sessionStorage.removeItem(key);
  }
}
