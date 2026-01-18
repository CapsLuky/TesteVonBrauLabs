import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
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
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        AuthService,
        NotificationService,
        {
          provide: Router,
          useValue: {
            navigate: jasmine.createSpy('navigate')
          }
        }
      ]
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
    it('should add Content-Type: application/json header to all requests', () => {
      httpClient.get('/test').subscribe();

      const req = httpTestingController.expectOne('/test');
      expect(req.request.headers.get('Content-Type')).toBe('application/json');

      req.flush({});
    });

    it('should add Authorization header with Basic Auth when user is authenticated', () => {
      // Mock authenticated state
      spyOn(authService, 'getAuthHeader').and.returnValue('Basic YWRtaW46YWRtaW4xMjM=');

      httpClient.get('/test').subscribe();

      const req = httpTestingController.expectOne('/test');
      expect(req.request.headers.get('Authorization')).toBe('Basic YWRtaW46YWRtaW4xMjM=');

      req.flush({});
    });

    it('should not add Authorization header when user is not authenticated', () => {
      // Mock unauthenticated state
      spyOn(authService, 'getAuthHeader').and.returnValue('');

      httpClient.get('/test').subscribe();

      const req = httpTestingController.expectOne('/test');
      expect(req.request.headers.has('Authorization')).toBe(false);

      req.flush({});
    });
  });

  describe('Error Handling - 401 Unauthorized', () => {
    it('should redirect to login on 401 error', () => {
      spyOn(notificationService, 'error');
      spyOn(authService, 'logout');

      httpClient.get('/test').subscribe({
        error: () => {}
      });

      const req = httpTestingController.expectOne('/test');
      req.flush('Unauthorized', { status: 401, statusText: 'Unauthorized' });

      expect(notificationService.error).toHaveBeenCalledWith('Sessão expirada. Faça login novamente.');
      expect(authService.logout).toHaveBeenCalled();
      expect(router.navigate).toHaveBeenCalledWith(['/login']);
    });
  });

  describe('Error Handling - 404 Not Found', () => {
    it('should display not found error notification on 404', () => {
      spyOn(notificationService, 'error');

      httpClient.get('/test').subscribe({
        error: () => {}
      });

      const req = httpTestingController.expectOne('/test');
      req.flush('Not Found', { status: 404, statusText: 'Not Found' });

      expect(notificationService.error).toHaveBeenCalledWith('Recurso não encontrado.');
    });
  });

  describe('Error Handling - 500 Internal Server Error', () => {
    it('should display server error notification on 500', () => {
      spyOn(notificationService, 'error');

      httpClient.get('/test').subscribe({
        error: () => {}
      });

      const req = httpTestingController.expectOne('/test');
      req.flush('Internal Server Error', { status: 500, statusText: 'Internal Server Error' });

      expect(notificationService.error).toHaveBeenCalledWith('Erro no servidor. Tente novamente mais tarde.');
    });
  });

  describe('Error Handling - Network Errors', () => {
    it('should display connection error notification on network error (status 0)', () => {
      spyOn(notificationService, 'error');

      httpClient.get('/test').subscribe({
        error: () => {}
      });

      const req = httpTestingController.expectOne('/test');
      req.flush('Network Error', { status: 0, statusText: 'Unknown Error' });

      expect(notificationService.error).toHaveBeenCalledWith('Erro de conexão. Verifique sua internet.');
    });

    it('should display connection error notification on client-side error', () => {
      spyOn(notificationService, 'error');

      httpClient.get('/test').subscribe({
        error: () => {}
      });

      const req = httpTestingController.expectOne('/test');
      req.error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });

      expect(notificationService.error).toHaveBeenCalledWith('Erro de conexão. Verifique sua internet.');
    });
  });

  describe('Error Handling - Other Errors', () => {
    it('should display generic error notification for other HTTP errors', () => {
      spyOn(notificationService, 'error');

      httpClient.get('/test').subscribe({
        error: () => {}
      });

      const req = httpTestingController.expectOne('/test');
      req.flush('Bad Request', { status: 400, statusText: 'Bad Request' });

      expect(notificationService.error).toHaveBeenCalledWith('Ocorreu um erro. Tente novamente.');
    });
  });

  describe('Error Propagation', () => {
    it('should re-throw errors after handling them', (done) => {
      httpClient.get('/test').subscribe({
        error: (error: HttpErrorResponse) => {
          expect(error.status).toBe(500);
          done();
        }
      });

      const req = httpTestingController.expectOne('/test');
      req.flush('Internal Server Error', { status: 500, statusText: 'Internal Server Error' });
    });
  });

  describe('Successful Requests', () => {
    it('should not interfere with successful requests', () => {
      const mockData = { id: 1, name: 'Test' };

      httpClient.get('/test').subscribe(data => {
        expect(data).toEqual(mockData);
      });

      const req = httpTestingController.expectOne('/test');
      req.flush(mockData);
    });
  });
});
