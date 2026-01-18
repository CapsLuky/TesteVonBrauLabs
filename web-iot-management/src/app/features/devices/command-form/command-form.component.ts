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
  imports: [ReactiveFormsModule],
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
    effect(() => {
      const cmd = this.command();
      this.buildForm();
    });
  }

  /**
   * Builds the form dynamically based on command parameters
   * Creates a FormControl for each parameter with required validation
   */
  buildForm(): void {
    const cmd = this.command();
    const controls: { [key: string]: FormControl } = {};

    // Create a FormControl for each parameter
    cmd.command.parameters.forEach((param) => {
      controls[param.name] = new FormControl('', [Validators.required]);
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
    this.deviceService.executeCommand(this.deviceId(), request).subscribe({
      next: (response) => {
        this.isExecuting.set(false);

        if (response.isSuccess && response.value) {
          const result = response.value;
          this.executionResult.set(result.response);

          if (result.success) {
            this.notificationService.success(
              `Comando executado com sucesso: ${result.response}`
            );
          } else {
            this.notificationService.error(
              `Erro ao executar comando: ${result.error || 'Erro desconhecido'}`
            );
          }

          // Emit event to parent component
          this.commandExecuted.emit(result);
        } else {
          // Handle API errors
          const errorMessage =
            response.errors.length > 0
              ? response.errors.map((e) => e.message).join(', ')
              : 'Erro ao executar comando';
          this.notificationService.error(errorMessage);
        }
      },
      error: (error) => {
        this.isExecuting.set(false);
        console.error('Error executing command:', error);
        this.notificationService.error(
          'Erro ao executar comando. Tente novamente.'
        );
      },
    });
  }

  /**
   * Resets the form to its initial state
   * Clears all field values and validation states
   */
  onReset(): void {
    this.form().reset();
    this.executionResult.set(null);
  }
}
