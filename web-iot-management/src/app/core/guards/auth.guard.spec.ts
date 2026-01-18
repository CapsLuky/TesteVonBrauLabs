import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { provideZonelessChangeDetection, signal } from '@angular/core';
import { authGuard } from './auth.guard';
import { AuthService } from '../services/auth.service';

describe('authGuard', () => {
  let mockRouter: jasmine.SpyObj<Router>;

  beforeEach(() => {
    // Create mock Router
    mockRouter = jasmine.createSpyObj('Router', ['createUrlTree']);

    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        { provide: Router, useValue: mockRouter }
      ]
    });
  });

  it('should allow access when user is authenticated', () => {
    // Arrange: Create mock AuthService with authenticated state
    const mockAuthService = {
      isAuthenticated: signal(true)
    } as Partial<AuthService> as AuthService;

    TestBed.overrideProvider(AuthService, { useValue: mockAuthService });

    const mockRoute: any = {};
    const mockState: any = { url: '/devices' };

    // Act
    const result = TestBed.runInInjectionContext(() =>
      authGuard(mockRoute, mockState)
    );

    // Assert
    expect(result).toBe(true);
    expect(mockRouter.createUrlTree).not.toHaveBeenCalled();
  });

  it('should redirect to login when user is not authenticated', () => {
    // Arrange: Create mock AuthService with unauthenticated state
    const mockAuthService = {
      isAuthenticated: signal(false)
    } as Partial<AuthService> as AuthService;

    TestBed.overrideProvider(AuthService, { useValue: mockAuthService });

    const mockRoute: any = {};
    const mockState: any = { url: '/devices' };
    const mockUrlTree = {} as UrlTree;

    mockRouter.createUrlTree.and.returnValue(mockUrlTree);

    // Act
    const result = TestBed.runInInjectionContext(() =>
      authGuard(mockRoute, mockState)
    );

    // Assert
    expect(result).toBe(mockUrlTree);
    expect(mockRouter.createUrlTree).toHaveBeenCalledWith(
      ['/login'],
      { queryParams: { returnUrl: '/devices' } }
    );
  });

  it('should preserve original URL in returnUrl query parameter', () => {
    // Arrange
    const mockAuthService = {
      isAuthenticated: signal(false)
    } as Partial<AuthService> as AuthService;

    TestBed.overrideProvider(AuthService, { useValue: mockAuthService });

    const mockRoute: any = {};
    const mockState: any = { url: '/devices/device-001' };
    const mockUrlTree = {} as UrlTree;

    mockRouter.createUrlTree.and.returnValue(mockUrlTree);

    // Act
    TestBed.runInInjectionContext(() =>
      authGuard(mockRoute, mockState)
    );

    // Assert
    expect(mockRouter.createUrlTree).toHaveBeenCalledWith(
      ['/login'],
      { queryParams: { returnUrl: '/devices/device-001' } }
    );
  });

  it('should preserve query parameters in original URL', () => {
    // Arrange
    const mockAuthService = {
      isAuthenticated: signal(false)
    } as Partial<AuthService> as AuthService;

    TestBed.overrideProvider(AuthService, { useValue: mockAuthService });

    const mockRoute: any = {};
    const mockState: any = { url: '/devices?filter=active' };
    const mockUrlTree = {} as UrlTree;

    mockRouter.createUrlTree.and.returnValue(mockUrlTree);

    // Act
    TestBed.runInInjectionContext(() =>
      authGuard(mockRoute, mockState)
    );

    // Assert
    expect(mockRouter.createUrlTree).toHaveBeenCalledWith(
      ['/login'],
      { queryParams: { returnUrl: '/devices?filter=active' } }
    );
  });

  it('should handle root path correctly', () => {
    // Arrange
    const mockAuthService = {
      isAuthenticated: signal(false)
    } as Partial<AuthService> as AuthService;

    TestBed.overrideProvider(AuthService, { useValue: mockAuthService });

    const mockRoute: any = {};
    const mockState: any = { url: '/' };
    const mockUrlTree = {} as UrlTree;

    mockRouter.createUrlTree.and.returnValue(mockUrlTree);

    // Act
    TestBed.runInInjectionContext(() =>
      authGuard(mockRoute, mockState)
    );

    // Assert
    expect(mockRouter.createUrlTree).toHaveBeenCalledWith(
      ['/login'],
      { queryParams: { returnUrl: '/' } }
    );
  });
});
