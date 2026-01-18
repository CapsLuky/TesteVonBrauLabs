import { Component, ChangeDetectionStrategy, signal, computed, inject } from '@angular/core';
import { FormGroup, FormControl, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

/**
 * Login component for user authentication.
 * Uses reactive forms, signals for state management, and Tailwind CSS for styling.
 * Handles returnUrl query parameter for post-login redirect.
 * Pre-fills credentials for demo purposes.
 */
@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule]
})
export class LoginComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  // Default credentials for demo
  private readonly DEFAULT_USERNAME = 'admin';
  private readonly DEFAULT_PASSWORD = 'admin123';

  // Signals for component state
  readonly username = signal<string>(this.DEFAULT_USERNAME);
  readonly password = signal<string>(this.DEFAULT_PASSWORD);
  readonly isLoading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);
  private readonly formValidSignal = signal<boolean>(false);

  // Reactive form with pre-filled values
  readonly loginForm = new FormGroup({
    username: new FormControl(this.DEFAULT_USERNAME, {
      nonNullable: true,
      validators: [Validators.required]
    }),
    password: new FormControl(this.DEFAULT_PASSWORD, {
      nonNullable: true,
      validators: [Validators.required]
    })
  });

  // Computed signal for form validation
  readonly isFormValid = computed(() => this.formValidSignal());

  constructor() {
    // Subscribe to form status changes and update signal
    this.loginForm.statusChanges.subscribe(() => {
      this.formValidSignal.set(this.loginForm.valid);
    });

    // Set initial validity
    this.formValidSignal.set(this.loginForm.valid);
  }

  /**
   * Handles form submission.
   * Authenticates user via AuthService and redirects on success.
   */
  onSubmit(): void {
    if (!this.isFormValid()) {
      return;
    }

    // Clear previous error
    this.errorMessage.set(null);
    this.isLoading.set(true);

    const username = this.loginForm.value.username!;
    const password = this.loginForm.value.password!;

    // Update signals
    this.username.set(username);
    this.password.set(password);

    // Authenticate
    this.authService.login(username, password).subscribe({
      next: (success) => {
        this.isLoading.set(false);

        if (success) {
          // Get return URL from query params or default to /devices
          const returnUrl = this.route.snapshot.queryParams['returnUrl'] || '/devices';
          this.router.navigate([returnUrl]);
        } else {
          this.errorMessage.set('Credenciais inválidas. Por favor, tente novamente.');
        }
      },
      error: () => {
        this.isLoading.set(false);
        this.errorMessage.set('Erro ao fazer login. Por favor, tente novamente.');
      }
    });
  }
}
