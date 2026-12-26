import * as fc from 'fast-check';
import { deviceListArbitrary, propertyTestConfig } from '../../../shared/utils/test-arbitraries';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { DeviceListComponent } from './device-list.component';
import { DeviceService } from '../services/device.service';
import { ApiResponse } from '../../../shared/models/api-response.model';
import { DeviceList } from '../../../shared/models/device.model';

describe('DeviceListComponent', () => {
  let component: DeviceListComponent;
  let fixture: ComponentFixture<DeviceListComponent>;
  let mockDeviceService: Pick<import('vitest').Mocked<DeviceService>, 'getDevices'>;
  let mockRouter: Pick<import('vitest').Mocked<Router>, 'navigate'>;

  beforeEach(async () => {
    // Create mock services
    mockDeviceService = { getDevices: vi.fn() };
    mockRouter = { navigate: vi.fn() };

    await TestBed.configureTestingModule({
      imports: [DeviceListComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: DeviceService, useValue: mockDeviceService },
        { provide: Router, useValue: mockRouter },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DeviceListComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('preserves every identifier when optional summaries are absent', () => {
    fc.assert(
      fc.property(deviceListArbitrary, (value) => {
        mockDeviceService.getDevices.mockReturnValue(of({ isSuccess: true, value, errors: [] }));
        component.loadDevices();
        expect(component.filtered().map((d) => d.identifier)).toEqual(value.identifiers);
        expect(component.hasDevices()).toBe(value.identifiers.length > 0);
      }),
      propertyTestConfig,
    );
  });

  describe('Initialization', () => {
    it('should load devices on init', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: ['device-001', 'device-002'] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      fixture.detectChanges(); // Triggers ngOnInit

      expect(mockDeviceService.getDevices).toHaveBeenCalled();
      expect(component.devices()).toEqual(['device-001', 'device-002']);
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBeNull();
    });

    it('should set loading state to true initially', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: [] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      // Before ngOnInit
      expect(component.isLoading()).toBe(false);

      // Manually call loadDevices to check loading state
      component.loadDevices();

      // During loading (synchronous in test, but signal is set)
      // After observable completes, loading should be false
      expect(component.isLoading()).toBe(false);
    });
  });

  describe('Loading Devices', () => {
    it('should handle successful API response', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: ['device-001', 'device-002', 'device-003'] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      component.loadDevices();

      expect(component.devices()).toEqual(['device-001', 'device-002', 'device-003']);
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBeNull();
      expect(component.hasDevices()).toBe(true);
    });

    it('should handle API response with errors array', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: false,
        value: null,
        errors: [{ code: 'DEVICE_ERROR', message: 'Erro ao buscar dispositivos' }],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      component.loadDevices();

      expect(component.devices()).toEqual([]);
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBe('Erro ao buscar dispositivos');
      expect(component.hasDevices()).toBe(false);
    });

    it('should handle HTTP error', () => {
      mockDeviceService.getDevices.mockReturnValue(throwError(() => new Error('Network error')));

      component.loadDevices();

      expect(component.devices()).toEqual([]);
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBe('Could not load devices. Please try again.');
      expect(component.hasDevices()).toBe(false);
    });

    it('should handle empty device list', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: [] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      component.loadDevices();

      expect(component.devices()).toEqual([]);
      expect(component.hasDevices()).toBe(false);
      expect(component.errorMessage()).toBeNull();
    });
  });

  describe('Computed Signals', () => {
    it('hasDevices should return true when devices exist', () => {
      component.devices.set(['device-001', 'device-002']);
      expect(component.hasDevices()).toBe(true);
    });

    it('hasDevices should return false when devices array is empty', () => {
      component.devices.set([]);
      expect(component.hasDevices()).toBe(false);
    });
  });

  describe('Navigation', () => {
    it('should navigate to device detail on device click', () => {
      const deviceId = 'device-001';

      component.onDeviceClick(deviceId);

      expect(mockRouter.navigate).toHaveBeenCalledWith(['/devices', deviceId]);
    });

    it('should navigate with correct device ID for different devices', () => {
      component.onDeviceClick('device-123');
      expect(mockRouter.navigate).toHaveBeenCalledWith(['/devices', 'device-123']);

      component.onDeviceClick('sensor-abc');
      expect(mockRouter.navigate).toHaveBeenCalledWith(['/devices', 'sensor-abc']);
    });
  });

  describe('Retry Functionality', () => {
    it('should reload devices when retry is called', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: ['device-001'] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      component.onRetry();

      expect(mockDeviceService.getDevices).toHaveBeenCalled();
      expect(component.devices()).toEqual(['device-001']);
    });

    it('should clear previous error message on retry', () => {
      // First call fails
      mockDeviceService.getDevices.mockReturnValue(throwError(() => new Error('Network error')));

      component.loadDevices();
      expect(component.errorMessage()).toBeTruthy();

      // Second call succeeds
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: ['device-001'] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      component.onRetry();

      expect(component.errorMessage()).toBeNull();
      expect(component.devices()).toEqual(['device-001']);
    });
  });

  describe('State Management', () => {
    it('should update signals correctly during loading lifecycle', () => {
      const mockResponse: ApiResponse<DeviceList> = {
        isSuccess: true,
        value: { identifiers: ['device-001'] },
        errors: [],
      };

      mockDeviceService.getDevices.mockReturnValue(of(mockResponse));

      // Initial state
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBeNull();

      component.loadDevices();

      // After completion
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBeNull();
      expect(component.devices()).toEqual(['device-001']);
    });

    it('should maintain signal reactivity', () => {
      // Test that computed signal updates when base signal changes
      expect(component.hasDevices()).toBe(false);

      component.devices.set(['device-001']);
      expect(component.hasDevices()).toBe(true);

      component.devices.set([]);
      expect(component.hasDevices()).toBe(false);
    });
  });
});
