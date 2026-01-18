import { Component, ChangeDetectionStrategy, signal, computed, inject, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { DeviceService } from '../services/device.service';
import { LoadingSpinnerComponent } from '../../../shared/components/loading-spinner/loading-spinner.component';
import { ErrorMessageComponent } from '../../../shared/components/error-message/error-message.component';
import { HeaderComponent } from '../../../shared/components/header/header.component';

/**
 * DeviceListComponent
 *
 * Componente standalone para exibir a lista de dispositivos IoT disponíveis.
 * Gerencia estados de carregamento, erro e lista vazia.
 * Utiliza signals para gerenciamento de estado reativo.
 *
 * @example
 * ```html
 * <app-device-list />
 * ```
 *
 * Requisitos: 2.1, 2.2, 2.3, 2.4, 2.5, 2.6, 7.4, 8.1, 8.2, 8.4, 10.1, 10.2, 10.3, 10.4, 10.5, 10.6, 10.11, 10.12, 10.13
 */
@Component({
  selector: 'app-device-list',
  templateUrl: './device-list.component.html',
  styleUrl: './device-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [LoadingSpinnerComponent, ErrorMessageComponent, HeaderComponent]
})
export class DeviceListComponent implements OnInit {
  private readonly deviceService = inject(DeviceService);
  private readonly router = inject(Router);

  // Signals for component state
  readonly devices = signal<string[]>([]);
  readonly isLoading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);

  // Computed signal to check if there are devices
  readonly hasDevices = computed(() => {
    const deviceList = this.devices();
    return deviceList ? deviceList.length > 0 : false;
  });

  ngOnInit(): void {
    this.loadDevices();
  }

  /**
   * Loads the list of devices from the API
   * Updates signals based on response or error
   */
  loadDevices(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.deviceService.getDevices().subscribe({
      next: (response) => {
        this.isLoading.set(false);

        if (response.isSuccess && response.value && response.value.identifiers) {
          this.devices.set(response.value.identifiers);
        } else {
          // Handle API errors from errors array
          const errorMsg = response.errors && response.errors.length > 0
            ? response.errors[0].message
            : 'Erro ao carregar dispositivos';
          this.errorMessage.set(errorMsg);
          this.devices.set([]);
        }
      },
      error: (error) => {
        this.isLoading.set(false);
        this.errorMessage.set('Erro ao carregar dispositivos. Por favor, tente novamente.');
        this.devices.set([]);
        console.error('Error loading devices:', error);
      }
    });
  }

  /**
   * Handles device click event
   * Navigates to device detail page
   * @param deviceId - The identifier of the clicked device
   */
  onDeviceClick(deviceId: string): void {
    this.router.navigate(['/devices', deviceId]);
  }

  /**
   * Handles retry button click
   * Reloads the device list
   */
  onRetry(): void {
    this.loadDevices();
  }
}
