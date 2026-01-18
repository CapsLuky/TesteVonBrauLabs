import { Injectable, signal, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { map, catchError } from 'rxjs/operators';
import { environment } from '../../../environments/environment';

/**
 * Response from the login endpoint containing the JWT token.
 */
interface LoginResponse {
  token: string;
}

/**
 * Authentication service managing user authentication state using Angular signals.
 * Authenticates users via JWT tokens, persists state in sessionStorage,
 * and provides Bearer token headers for HTTP requests.
 */
@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly STORAGE_KEY = 'auth_state';
  private readonly TOKEN_KEY = 'jwt_token';
  private readonly USER_KEY = 'current_user';

  // Private writable signals
  private readonly _isAuthenticated = signal<boolean>(this.loadAuthState());
  private readonly _currentUser = signal<string | null>(this.loadCurrentUser());

  // Public readonly signals
  readonly isAuthenticated = this._isAuthenticated.asReadonly();
  readonly currentUser = this._currentUser.asReadonly();

  constructor() {
    // Restore authentication state from sessionStorage on service initialization
    this.restoreAuthState();
  }

  /**
   * Authenticates user with provided credentials via JWT.
   * Calls the backend /api/auth/login endpoint to obtain a JWT token.
   * Persists authentication state and token in sessionStorage on success.
   *
   * @param username - Username to authenticate
   * @param password - Password to authenticate
   * @returns Observable<boolean> - true if authentication successful, false otherwise
   */
  login(username: string, password: string): Observable<boolean> {
    const loginUrl = `${environment.apiUrl}/auth/login`;

    return this.http.post<LoginResponse>(loginUrl, { username, password }).pipe(
      map((response) => {
        if (response && response.token) {
          // Update signals
          this._isAuthenticated.set(true);
          this._currentUser.set(username);

          // Persist state in sessionStorage
          this.persistAuthState(username, response.token);

          return true;
        }

        // Clear state on failed login
        this.clearAuthState();
        return false;
      }),
      catchError(() => {
        // Clear state on error
        this.clearAuthState();
        return of(false);
      })
    );
  }

  /**
   * Logs out the current user.
   * Clears authentication state from signals and sessionStorage.
   */
  logout(): void {
    // Clear signals
    this._isAuthenticated.set(false);
    this._currentUser.set(null);

    // Clear sessionStorage
    this.clearAuthState();
  }

  /**
   * Returns the JWT Bearer token for HTTP requests.
   *
   * @returns string | null - JWT token or null if not authenticated
   */
  getToken(): string | null {
    return sessionStorage.getItem(this.TOKEN_KEY);
  }

  /**
   * Returns the Bearer Auth header value for HTTP requests.
   *
   * @returns string - Bearer Auth header value (e.g., "Bearer eyJhbGc...")
   */
  getAuthHeader(): string {
    const token = this.getToken();

    if (!token) {
      return '';
    }

    return `Bearer ${token}`;
  }

  /**
   * Persists authentication state in sessionStorage
   */
  private persistAuthState(username: string, token: string): void {
    sessionStorage.setItem(this.STORAGE_KEY, 'true');
    sessionStorage.setItem(this.TOKEN_KEY, token);
    sessionStorage.setItem(this.USER_KEY, username);
  }

  /**
   * Clears authentication state from sessionStorage
   */
  private clearAuthState(): void {
    sessionStorage.removeItem(this.STORAGE_KEY);
    sessionStorage.removeItem(this.TOKEN_KEY);
    sessionStorage.removeItem(this.USER_KEY);
  }

  /**
   * Loads authentication state from sessionStorage
   */
  private loadAuthState(): boolean {
    return sessionStorage.getItem(this.STORAGE_KEY) === 'true';
  }

  /**
   * Loads current user from sessionStorage
   */
  private loadCurrentUser(): string | null {
    return sessionStorage.getItem(this.USER_KEY);
  }

  /**
   * Restores authentication state from sessionStorage on service initialization
   */
  private restoreAuthState(): void {
    const isAuth = this.loadAuthState();
    const user = this.loadCurrentUser();
    const token = this.getToken();

    if (isAuth && user && token) {
      this._isAuthenticated.set(true);
      this._currentUser.set(user);
    } else {
      // Clear inconsistent state
      this.clearAuthState();
      this._isAuthenticated.set(false);
      this._currentUser.set(null);
    }
  }
}
