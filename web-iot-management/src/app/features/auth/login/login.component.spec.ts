import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { Router, ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { LoginComponent } from './login.component';
import { AuthService } from '../../../core/services/auth.service';

describe('LoginComponent', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;
  let authService: import('vitest').Mocked<AuthService>;
  let router: import('vitest').Mocked<Router>;
  let activatedRoute: any;

  beforeEach(async () => {
    const authServiceSpy = { login: vi.fn() };
    const routerSpy = { navigate: vi.fn() };

    activatedRoute = {
      snapshot: {
        queryParams: {},
      },
    };

    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: AuthService, useValue: authServiceSpy },
        { provide: Router, useValue: routerSpy },
        { provide: ActivatedRoute, useValue: activatedRoute },
      ],
    }).compileComponents();

    authService = TestBed.inject(AuthService) as import('vitest').Mocked<AuthService>;
    router = TestBed.inject(Router) as import('vitest').Mocked<Router>;

    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('Form Validation', () => {
    it('should have invalid form when empty', () => {
      expect(component.loginForm.valid).toBe(false);
      expect(component.isFormValid()).toBe(false);
    });

    it('should have invalid form when username is empty', () => {
      component.loginForm.controls.username.setValue('');
      component.loginForm.controls.password.setValue('sample-pass');

      expect(component.loginForm.valid).toBe(false);
      expect(component.isFormValid()).toBe(false);
    });

    it('should have invalid form when password is empty', () => {
      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('');

      expect(component.loginForm.valid).toBe(false);
      expect(component.isFormValid()).toBe(false);
    });

    it('should have valid form when both fields are filled', () => {
      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('sample-pass');

      expect(component.loginForm.valid).toBe(true);
      expect(component.isFormValid()).toBe(true);
    });
  });

  describe('Login Submission', () => {
    it('should not submit when form is invalid', () => {
      component.loginForm.controls.username.setValue('');
      component.loginForm.controls.password.setValue('');

      component.onSubmit();

      expect(authService.login).not.toHaveBeenCalled();
    });

    it('should call authService.login with correct credentials on valid submission', () => {
      authService.login.mockReturnValue(of(true));

      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('sample-pass');

      component.onSubmit();

      expect(authService.login).toHaveBeenCalledWith('admin', 'sample-pass');
    });

    it('should navigate to /devices on successful login', () => {
      authService.login.mockReturnValue(of(true));

      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('sample-pass');

      component.onSubmit();

      expect(router.navigate).toHaveBeenCalledWith(['/devices']);
    });

    it('should navigate to returnUrl when provided in query params', () => {
      authService.login.mockReturnValue(of(true));
      activatedRoute.snapshot.queryParams = { returnUrl: '/devices/123' };

      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('sample-pass');

      component.onSubmit();

      expect(router.navigate).toHaveBeenCalledWith(['/devices/123']);
    });

    it('should set error message on failed login', () => {
      authService.login.mockReturnValue(of(false));

      component.loginForm.controls.username.setValue('wrong');
      component.loginForm.controls.password.setValue('wrong');

      component.onSubmit();

      expect(component.errorMessage()).toBe('Incorrect username or password. Try again.');
      expect(component.isLoading()).toBe(false);
    });

    it('should keep the username and clear the password after submission', () => {
      authService.login.mockReturnValue(of(true));

      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('sample-pass');

      component.onSubmit();

      expect(component.loginForm.controls.username.value).toBe('admin');
      expect(component.loginForm.controls.password.value).toBe('');
    });
  });

  describe('Template Rendering', () => {
    it('should render login form', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      expect(compiled.querySelector('form')).toBeTruthy();
    });

    it('should render username input', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const usernameInput = compiled.querySelector('#username');
      expect(usernameInput).toBeTruthy();
      expect(usernameInput?.getAttribute('type')).toBe('text');
    });

    it('should render password input', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const passwordInput = compiled.querySelector('#password');
      expect(passwordInput).toBeTruthy();
      expect(passwordInput?.getAttribute('type')).toBe('password');
    });

    it('should render submit button', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const submitButton = compiled.querySelector('button[type="submit"]');
      expect(submitButton).toBeTruthy();
    });

    it('should disable submit button when form is invalid', () => {
      component.loginForm.controls.username.setValue('');
      component.loginForm.controls.password.setValue('');
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const submitButton = compiled.querySelector('button[type="submit"]') as HTMLButtonElement;
      expect(submitButton.disabled).toBe(true);
    });

    it('should enable submit button when form is valid', () => {
      component.loginForm.controls.username.setValue('admin');
      component.loginForm.controls.password.setValue('sample-pass');
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const submitButton = compiled.querySelector('button[type="submit"]') as HTMLButtonElement;
      expect(submitButton.disabled).toBe(false);
    });

    it('should display error message when errorMessage signal is set', () => {
      component.errorMessage.set('Test error message');
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const errorDiv = compiled.querySelector('.bg-error-50');
      expect(errorDiv).toBeTruthy();
      expect(errorDiv?.textContent).toContain('Test error message');
    });

    it('should not display error message when errorMessage signal is null', () => {
      component.errorMessage.set(null);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const errorDiv = compiled.querySelector('.bg-error-50');
      expect(errorDiv).toBeFalsy();
    });

    it('should display loading state when isLoading is true', () => {
      component.isLoading.set(true);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const loadingSpinner = compiled.querySelector('.animate-spin');
      expect(loadingSpinner).toBeTruthy();
    });
  });
});
