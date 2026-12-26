import {
  Component,
  ChangeDetectionStrategy,
  signal,
  computed,
  inject,
  OnInit,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { DeviceService } from '../services/device.service';
import { Device } from '../../../shared/models/device.model';
import { CommandDescription } from '../../../shared/models/command.model';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { ErrorMessageComponent } from '../../../shared/components/error-message/error-message.component';
import { CommandFormComponent } from '../command-form/command-form.component';
import { HeaderComponent } from '../../../shared/components/header/header.component';

/**
 * DeviceDetailComponent
 *
 * Componente standalone para exibir informações detalhadas de um dispositivo IoT específico.
 * Permite visualizar comandos disponíveis e executá-los através do CommandFormComponent.
 * Utiliza signals para gerenciamento de estado reativo.
 *
 * @example
 * ```html
 * <app-device-detail />
 * ```
 *
 * Requisitos: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 7.4, 8.1, 8.2, 10.1, 10.2, 10.3, 10.4, 10.5, 10.6, 10.11, 10.12
 */
@Component({
  selector: 'app-device-detail',
  templateUrl: './device-detail.component.html',
  styleUrl: './device-detail.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LoadingSpinnerComponent, ErrorMessageComponent, CommandFormComponent, HeaderComponent],
})
export class DeviceDetailComponent implements OnInit {
  private readonly deviceService = inject(DeviceService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  // Extract deviceId from route params
  private readonly deviceId = signal<string>('');

  // Signals for component state
  readonly device = signal<Device | null>(null);
  readonly selectedCommand = signal<CommandDescription | null>(null);
  readonly isLoading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);

  // Computed signal to check if device has commands
  readonly hasCommands = computed(() => {
    const dev = this.device();
    return dev !== null && dev.commands.length > 0;
  });

  ngOnInit(): void {
    // Extract deviceId from route params
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.deviceId.set(id);
      this.loadDevice();
    } else {
      this.errorMessage.set('Missing device ID');
    }
  }

  /**
   * Loads device details from the API
   * Updates signals based on response or error
   */
  loadDevice(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    this.device.set(null);
    this.selectedCommand.set(null);

    this.deviceService.getDeviceById(this.deviceId()).subscribe({
      next: (response) => {
        this.isLoading.set(false);

        if (response.isSuccess && response.value) {
          this.device.set(response.value);
          if (response.value.commands[0]?.operation && response.value.available)
            this.selectedCommand.set(response.value.commands[0]);
        } else {
          // Handle API errors from errors array
          const errorMsg =
            response.errors.length > 0
              ? response.errors[0].message
              : 'Could not load device details';
          this.errorMessage.set(errorMsg);
        }
      },
      error: (error) => {
        this.isLoading.set(false);
        this.errorMessage.set('Could not load device. Please try again.');
        console.error('Error loading device:', error);
      },
    });
  }

  /**
   * Handles command selection
   * Updates selectedCommand signal to display CommandFormComponent
   * @param command - The selected command description
   */
  onCommandSelect(command: CommandDescription): void {
    this.selectedCommand.set(command);
  }

  /**
   * Navigates back to the device list
   */
  onBackToList(): void {
    this.router.navigate(['/devices']);
  }
}
