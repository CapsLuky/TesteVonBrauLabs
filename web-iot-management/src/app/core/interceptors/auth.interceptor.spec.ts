import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
  withXhr,
} from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from '../services/auth.service';
import { NotificationService } from '../services/notification.service';

describe('authInterceptor', () => {
  let httpClient: HttpClient;
  let httpTestingController: HttpTestingController;
  let authService: AuthService;
  let notificationService: NotificationService;
  let router: Router;

  beforeEach(() => {
    // Clear sessionStorage before each test
    sessionStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(withXhr(), withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        AuthService,
        NotificationService,
        {
          provide: Router,
          useValue: {
            navigate: vi.fn(),
          },
        },
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpTestingController = TestBed.inject(HttpTestingController);
    authService = TestBed.inject(AuthService);
    notificationService = TestBed.inject(NotificationService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpTestingController.verify();
    sessionStorage.clear();
  });

  describe('Header Addition', () => {
    it('should add Accept: application/json header to all requests', () => {
      httpClient.get('/api/test').subscribe();

      const req = httpTestingController.expectOne('/api/test');
      expect(req.request.headers.get('Accept')).toBe('application/json');

      req.flush({});
    });

    it('should add Authorization header with JWT when user is authenticated', () => {
      // Mock authenticated state
      vi.spyOn(authService, 'getAuthHeader').mockReturnValue('Bearer test-token');

      httpClient.get('/api/test').subscribe();

      const req = httpTestingController.expectOne('/api/test');
      expect(req.request.headers.get('Authorization')).toBe('Bearer test-token');

      req.flush({});
    });

    it('should not add Authorization header when user is not authenticated', () => {
      // Mock unauthenticated state
      vi.spyOn(authService, 'getAuthHeader').mockReturnValue('');

      httpClient.get('/api/test').subscribe();

      const req = httpTestingController.expectOne('/api/test');
      expect(req.request.headers.has('Authorization')).toBe(false);

      req.flush({});
    });
  });

  describe('Error Handling - 401 Unauthorized', () => {
    it('should redirect to login on 401 error', () => {
      vi.spyOn(notificationService, 'error');
      vi.spyOn(authService, 'logout');

      httpClient.get('/api/test').subscribe({
        error: () => {},
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush('Unauthorized', { status: 401, statusText: 'Unauthorized' });

      expect(notificationService.error).toHaveBeenCalledWith('Session expired. Sign in again.');
      expect(authService.logout).toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/login']);
    });
  });

  describe('Error Handling - 404 Not Found', () => {
    it('should display not found error notification on 404', () => {
      vi.spyOn(notificationService, 'error');

      httpClient.get('/api/test').subscribe({
        error: () => {},
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush('Not Found', { status: 404, statusText: 'Not Found' });

      expect(notificationService.error).toHaveBeenCalledWith('Resource not found.');
    });
  });

  describe('Error Handling - 500 Internal Server Error', () => {
    it('should display server error notification on 500', () => {
      vi.spyOn(notificationService, 'error');

      httpClient.get('/api/test').subscribe({
        error: () => {},
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush('Internal Server Error', { status: 500, statusText: 'Internal Server Error' });

      expect(notificationService.error).toHaveBeenCalledWith('Server error. Try again later.');
    });
  });

  describe('Error Handling - Network Errors', () => {
    it('should display connection error notification on network error (status 0)', () => {
      vi.spyOn(notificationService, 'error');

      httpClient.get('/api/test').subscribe({
        error: () => {},
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush('Network Error', { status: 0, statusText: 'Unknown Error' });

      expect(notificationService.error).toHaveBeenCalledWith(
        'Connection failed. Check the local services.',
      );
    });

    it('should display connection error notification on client-side error', () => {
      vi.spyOn(notificationService, 'error');

      httpClient.get('/api/test').subscribe({
        error: () => {},
      });

      const req = httpTestingController.expectOne('/api/test');
      req.error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

      expect(notificationService.error).toHaveBeenCalledWith(
        'Connection failed. Check the local services.',
      );
    });
  });

  describe('Error Handling - Other Errors', () => {
    it('should display generic error notification for other HTTP errors', () => {
      vi.spyOn(notificationService, 'error');

      httpClient.get('/api/test').subscribe({
        error: () => {},
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush('Bad Request', { status: 400, statusText: 'Bad Request' });

      expect(notificationService.error).toHaveBeenCalledWith('Request failed. Try again.');
    });
  });

  describe('Error Propagation', () => {
    it('should re-throw errors after handling them', () => {
      httpClient.get('/api/test').subscribe({
        error: (error: HttpErrorResponse) => {
          expect(error.status).toBe(500);
          expect.assertions(1);
        },
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush('Internal Server Error', { status: 500, statusText: 'Internal Server Error' });
    });
  });

  describe('Successful Requests', () => {
    it('should not interfere with successful requests', () => {
      const mockData = { id: 1, name: 'Test' };

      httpClient.get('/api/test').subscribe((data) => {
        expect(data).toEqual(mockData);
      });

      const req = httpTestingController.expectOne('/api/test');
      req.flush(mockData);
    });
  });
});
