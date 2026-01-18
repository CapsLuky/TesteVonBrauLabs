import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { AuthService } from './auth.service';
import { environment } from '../../../environments/environment';

describe('AuthService', () => {
  let service: AuthService;

  beforeEach(() => {
    // Clear sessionStorage before each test
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        AuthService
      ]
    });
    service = TestBed.inject(AuthService);
  });

  afterEach(() => {
    // Clean up sessionStorage after each test
    sessionStorage.clear();
  });

  describe('initialization', () => {
    it('should be created', () => {
      expect(service).toBeTruthy();
    });

    it('should initialize with unauthenticated state when no stored state exists', () => {
      expect(service.isAuthenticated()).toBe(false);
      expect(service.currentUser()).toBeNull();
    });

    it('should restore authentication state from sessionStorage', () => {
      // Setup: Store auth state
      sessionStorage.setItem('auth_state', 'true');
      sessionStorage.setItem('auth_credentials', JSON.stringify({
        username: 'admin',
        password: 'admin123'
      }));

      // Create new service instance to trigger restoration
      const newService = new AuthService();

      expect(newService.isAuthenticated()).toBe(true);
      expect(newService.currentUser()).toBe('admin');
    });

    it('should clear inconsistent state when only auth_state exists', () => {
      // Setup: Store only auth_state without credentials
      sessionStorage.setItem('auth_state', 'true');

      // Create new service instance
      const newService = new AuthService();

      expect(newService.isAuthenticated()).toBe(false);
      expect(newService.currentUser()).toBeNull();
      expect(sessionStorage.getItem('auth_state')).toBeNull();
    });
  });

  describe('login()', () => {
    it('should authenticate with valid credentials (admin/admin123)', (done) => {
      service.login('admin', 'admin123').subscribe(result => {
        expect(result).toBe(true);
        expect(service.isAuthenticated()).toBe(true);
        expect(service.currentUser()).toBe('admin');
        done();
      });
    });

    it('should reject invalid username', (done) => {
      service.login('wronguser', 'admin123').subscribe(result => {
        expect(result).toBe(false);
        expect(service.isAuthenticated()).toBe(false);
        expect(service.currentUser()).toBeNull();
        done();
      });
    });

    it('should reject invalid password', (done) => {
      service.login('admin', 'wrongpassword').subscribe(result => {
        expect(result).toBe(false);
        expect(service.isAuthenticated()).toBe(false);
        expect(service.currentUser()).toBeNull();
        done();
      });
    });

    it('should reject empty credentials', (done) => {
      service.login('', '').subscribe(result => {
        expect(result).toBe(false);
        expect(service.isAuthenticated()).toBe(false);
        expect(service.currentUser()).toBeNull();
        done();
      });
    });

    it('should persist authentication state in sessionStorage on success', (done) => {
      service.login('admin', 'admin123').subscribe(() => {
        expect(sessionStorage.getItem('auth_state')).toBe('true');

        const storedCredentials = sessionStorage.getItem('auth_credentials');
        expect(storedCredentials).toBeTruthy();

        const credentials = JSON.parse(storedCredentials!);
        expect(credentials.username).toBe('admin');
        expect(credentials.password).toBe('admin123');
        done();
      });
    });

    it('should clear state on failed login', (done) => {
      // First login successfully
      service.login('admin', 'admin123').subscribe(() => {
        // Then try to login with invalid credentials
        service.login('wrong', 'wrong').subscribe(() => {
          expect(sessionStorage.getItem('auth_state')).toBeNull();
          expect(sessionStorage.getItem('auth_credentials')).toBeNull();
          done();
        });
      });
    });

    it('should validate against environment configuration', (done) => {
      const validUsername = environment.auth.username;
      const validPassword = environment.auth.password;

      service.login(validUsername, validPassword).subscribe(result => {
        expect(result).toBe(true);
        done();
      });
    });
  });

  describe('logout()', () => {
    it('should clear authentication state', (done) => {
      // First login
      service.login('admin', 'admin123').subscribe(() => {
        expect(service.isAuthenticated()).toBe(true);

        // Then logout
        service.logout();

        expect(service.isAuthenticated()).toBe(false);
        expect(service.currentUser()).toBeNull();
        done();
      });
    });

    it('should clear sessionStorage on logout', (done) => {
      // First login
      service.login('admin', 'admin123').subscribe(() => {
        expect(sessionStorage.getItem('auth_state')).toBe('true');

        // Then logout
        service.logout();

        expect(sessionStorage.getItem('auth_state')).toBeNull();
        expect(sessionStorage.getItem('auth_credentials')).toBeNull();
        done();
      });
    });

    it('should be idempotent (safe to call multiple times)', () => {
      service.logout();
      service.logout();
      service.logout();

      expect(service.isAuthenticated()).toBe(false);
      expect(service.currentUser()).toBeNull();
    });
  });

  describe('getAuthHeader()', () => {
    it('should return empty string when not authenticated', () => {
      const header = service.getAuthHeader();
      expect(header).toBe('');
    });

    it('should return Basic Auth header with base64 encoded credentials', (done) => {
      service.login('admin', 'admin123').subscribe(() => {
        const header = service.getAuthHeader();

        expect(header).toContain('Basic ');

        // Decode and verify
        const base64Part = header.replace('Basic ', '');
        const decoded = atob(base64Part);
        expect(decoded).toBe('admin:admin123');
        done();
      });
    });

    it('should return correct format for HTTP Authorization header', (done) => {
      service.login('admin', 'admin123').subscribe(() => {
        const header = service.getAuthHeader();

        // Should match pattern: "Basic <base64>"
        expect(header).toMatch(/^Basic [A-Za-z0-9+/=]+$/);
        done();
      });
    });

    it('should return consistent header value for same credentials', (done) => {
      service.login('admin', 'admin123').subscribe(() => {
        const header1 = service.getAuthHeader();
        const header2 = service.getAuthHeader();

        expect(header1).toBe(header2);
        done();
      });
    });
  });

  describe('signal reactivity', () => {
    it('should update isAuthenticated signal on login', (done) => {
      expect(service.isAuthenticated()).toBe(false);

      service.login('admin', 'admin123').subscribe(() => {
        expect(service.isAuthenticated()).toBe(true);
        done();
      });
    });

    it('should update currentUser signal on login', (done) => {
      expect(service.currentUser()).toBeNull();

      service.login('admin', 'admin123').subscribe(() => {
        expect(service.currentUser()).toBe('admin');
        done();
      });
    });

    it('should update signals on logout', (done) => {
      service.login('admin', 'admin123').subscribe(() => {
        expect(service.isAuthenticated()).toBe(true);
        expect(service.currentUser()).toBe('admin');

        service.logout();

        expect(service.isAuthenticated()).toBe(false);
        expect(service.currentUser()).toBeNull();
        done();
      });
    });

    it('should expose readonly signals', () => {
      // Verify signals are readonly (TypeScript compile-time check)
      // At runtime, we can verify they are signal functions
      expect(typeof service.isAuthenticated).toBe('function');
      expect(typeof service.currentUser).toBe('function');
    });
  });

  describe('edge cases', () => {
    it('should handle corrupted sessionStorage data gracefully', () => {
      sessionStorage.setItem('auth_credentials', 'invalid-json');

      const newService = new AuthService();

      expect(newService.isAuthenticated()).toBe(false);
      expect(newService.currentUser()).toBeNull();
    });

    it('should handle case-sensitive credentials', (done) => {
      service.login('Admin', 'admin123').subscribe(result => {
        expect(result).toBe(false);
        done();
      });
    });

    it('should handle whitespace in credentials', (done) => {
      service.login(' admin ', ' admin123 ').subscribe(result => {
        expect(result).toBe(false);
        done();
      });
    });

    it('should handle special characters in credentials', (done) => {
      service.login('admin!@#', 'admin123!@#').subscribe(result => {
        expect(result).toBe(false);
        done();
      });
    });
  });

  describe('persistence across page reloads', () => {
    it('should maintain authentication state after service recreation', (done) => {
      // Login with first instance
      service.login('admin', 'admin123').subscribe(() => {
        expect(service.isAuthenticated()).toBe(true);

        // Create new service instance (simulating page reload)
        const newService = new AuthService();

        expect(newService.isAuthenticated()).toBe(true);
        expect(newService.currentUser()).toBe('admin');
        done();
      });
    });

    it('should maintain unauthenticated state after service recreation', () => {
      expect(service.isAuthenticated()).toBe(false);

      // Create new service instance
      const newService = new AuthService();

      expect(newService.isAuthenticated()).toBe(false);
      expect(newService.currentUser()).toBeNull();
    });
  });
});
