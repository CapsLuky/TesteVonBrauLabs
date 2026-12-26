import { DatePipe, JsonPipe, TitleCasePipe } from '@angular/common';
import { Subscription } from 'rxjs';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CommandDescription } from '../../../shared/models/command.model';
import { CommandExecutionResult } from '../../../shared/models/command-execution.model';
import { DeviceService } from '../services/device.service';
import { NotificationService } from '../../../core/services/notification.service';

/**
 * CommandFormComponent dynamically generates form fields based on command parameters
 * and executes commands on IoT devices.
 *
 * Features:
 * - Dynamic form generation based on command parameters
 * - Reactive form validation
 * - Command execution with loading state
 * - Success/error notifications
 * - Event emission on command execution
 */
@Component({
  selector: 'app-command-form',
  imports: [ReactiveFormsModule, DatePipe, JsonPipe, TitleCasePipe],
  templateUrl: './command-form.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CommandFormComponent {
  // Injected services
  private readonly deviceService = inject(DeviceService);
  private readonly notificationService = inject(NotificationService);

  // Input signals
  readonly deviceId = input.required<string>();
  readonly command = input.required<CommandDescription>();

  // Output signal
  readonly commandExecuted = output<CommandExecutionResult>();

  // State signals
  readonly form = signal<FormGroup>(new FormGroup({}));
  readonly isExecuting = signal<boolean>(false);
  readonly result = signal<CommandExecutionResult | null>(null);
  readonly failure = signal('');
  private pending?: Subscription;
  used = '';
  readonly executionResult = signal<string | null>(null);
  readonly formValid = signal<boolean>(false);

  // Computed signals
  readonly hasParameters = computed(() => {
    const cmd = this.command();
    return cmd.command.parameters.length > 0;
  });

  readonly isFormValid = computed(() => {
    return this.formValid();
  });

  constructor() {
    // Rebuild form whenever command changes
    effect((cleanup) => {
      cleanup(() => this.pending?.unsubscribe());
      this.buildForm();
    });
  }

  /**
   * Builds the form dynamically based on command parameters
   * Creates a FormControl for each parameter with required validation
   */
  buildForm(): void {
    const cmd = this.command();
    this.isExecuting.set(false);
    this.result.set(null);
    this.failure.set('');
    this.executionResult.set(null);
    const controls: { [key: string]: FormControl } = {};

    // Create a FormControl for each parameter
    cmd.command.parameters.forEach((param) => {
      const rules = param.required === false ? [] : [Validators.required];
      if (param.options?.length)
        rules.push((c) => (param.options?.includes(c.value) ? null : { option: true }));
      if (param.type === 'integer')
        rules.push(
          Validators.pattern(/^[1-9][0-9]*$/),
          Validators.min(param.minimum!),
          Validators.max(param.maximum!),
        );
      if (param.type === 'time') rules.push(Validators.pattern(/^([01][0-9]|2[0-3]):[0-5][0-9]$/));
      controls[param.name] = new FormControl('', rules);
    });

    // Update the form signal with the new FormGroup
    const newForm = new FormGroup(controls);
    this.form.set(newForm);

    // Subscribe to form value changes to update validity signal
    newForm.valueChanges.subscribe(() => {
      this.formValid.set(newForm.valid);
    });

    // Set initial validity
    this.formValid.set(newForm.valid);
  }

  /**
   * Executes the command on the device
   * Validates form, sends request to DeviceService, and handles response
   */
  onExecute(): void {
    // Prevent execution if form is invalid or already executing
    if (!this.isFormValid() || this.isExecuting()) {
      return;
    }

    // Mark form as touched to show validation errors
    this.form().markAllAsTouched();

    // Double-check validity after marking as touched
    if (!this.form().valid) {
      return;
    }

    // Set executing state
    this.isExecuting.set(true);
    this.executionResult.set(null);

    const cmd = this.command();
    const formValue = this.form().value;

    // Build command execution request
    const request = {
      deviceId: this.deviceId(),
      command: cmd.command.commandString,
      parameters: formValue as Record<string, string>,
    };

    // Execute command via DeviceService
    this.result.set(null);
    this.failure.set('');
    this.used =
      Object.entries(request.parameters)
        .map(([k, v]) => k + ' = ' + v)
        .join(', ') || 'None';
    this.pending = this.deviceService.executeCommand(this.deviceId(), request).subscribe({
      next: (response) => {
        this.isExecuting.set(false);

        if (response.isSuccess && response.value) {
          const result = response.value;
          this.executionResult.set(result.response);

          if (result.success) {
            this.result.set(result);
            if (!result.data)
              this.notificationService.success('Command completed: ' + result.response);
          } else {
            this.notificationService.error(`Command failed: ${result.error || 'Unknown error'}`);
          }

          // Emit event to parent component
          this.commandExecuted.emit(result);
        } else {
          // Handle API errors
          const errorMessage =
            response.errors.length > 0
              ? response.errors.map((e) => e.message).join(', ')
              : 'Command failed';
          this.notificationService.error(errorMessage);
        }
      },
      error: (error) => {
        this.isExecuting.set(false);
        this.failure.set(
          error.status === 504
            ? 'Command timed out. Try again.'
            : error.status === 503
              ? 'Device unavailable.'
              : 'Check the parameters and try again.',
        );
        this.notificationService.error('Command failed. Try again.');
      },
    });
  }

  /**
   * Resets the form to its initial state
   * Clears all field values and validation states
   */
  onReset(): void {
    this.result.set(null);
    this.failure.set('');
    this.form().reset();
    this.executionResult.set(null);
  }
}
