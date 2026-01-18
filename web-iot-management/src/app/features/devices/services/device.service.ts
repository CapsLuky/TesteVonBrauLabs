import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApiResponse } from '../../../shared/models/api-response.model';
import { Device, DeviceList } from '../../../shared/models/device.model';
import {
  CommandExecutionRequest,
  CommandExecutionResult,
} from '../../../shared/models/command-execution.model';

/**
 * Service for managing IoT device operations
 * Handles all HTTP communication with the device API
 */
@Injectable({
  providedIn: 'root',
})
export class DeviceService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  /**
   * Retrieves the list of all available devices
   * @returns Observable of ApiResponse containing device list
   */
  getDevices(): Observable<ApiResponse<DeviceList>> {
    return this.http.get<ApiResponse<DeviceList>>(`${this.apiUrl}/device`);
  }

  /**
   * Retrieves detailed information for a specific device
   * @param id - The device identifier
   * @returns Observable of ApiResponse containing device details
   */
  getDeviceById(id: string): Observable<ApiResponse<Device>> {
    return this.http.get<ApiResponse<Device>>(`${this.apiUrl}/device/${id}`);
  }

  /**
   * Executes a command on a specific device
   * @param deviceId - The device identifier
   * @param request - The command execution request with command name and parameters
   * @returns Observable of ApiResponse containing command execution result
   */
  executeCommand(
    deviceId: string,
    request: CommandExecutionRequest
  ): Observable<ApiResponse<CommandExecutionResult>> {
    return this.http.post<ApiResponse<CommandExecutionResult>>(
      `${this.apiUrl}/device/${deviceId}/execute-command`,
      request
    );
  }
}
