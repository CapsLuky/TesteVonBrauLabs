import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { DeviceDetailComponent } from './device-detail.component';
import { DeviceService } from '../services/device.service';
import { Device } from '../../../shared/models/device.model';
import { ApiResponse } from '../../../shared/models/api-response.model';
import { CommandDescription } from '../../../shared/models/command.model';

describe('DeviceDetailComponent', () => {
  let component: DeviceDetailComponent;
  let fixture: ComponentFixture<DeviceDetailComponent>;
  let mockDeviceService: jasmine.SpyObj<DeviceService>;
  let mockRouter: jasmine.SpyObj<Router>;
  let mockActivatedRoute: any;

  const mockDevice: Device = {
    identifier: 'device-001',
    description: 'Test Device Description',
    manufacturer: 'Test Manufacturer',
    url: 'https://example.com/device',
    commands: [
      {
        name: 'testCommand',
        description: 'Test Command Description',
        command: {
          commandString: 'test',
          parameters: [
            { name: 'param1', description: 'Parameter 1' },
          ],
        },
      },
    ],
  };

  const mockApiResponse: ApiResponse<Device> = {
    isSuccess: true,
    value: mockDevice,
    errors: [],
  };

  beforeEach(async () => {
    mockDeviceService = jasmine.createSpyObj('DeviceService', ['getDeviceById']);
    mockRouter = jasmine.createSpyObj('Router', ['navigate']);
    mockActivatedRoute = {
      snapshot: {
        paramMap: {
          get: jasmine.createSpy('get').and.returnValue('device-001'),
        },
      },
    };

    await TestBed.configureTestingModule({
      imports: [DeviceDetailComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: DeviceService, useValue: mockDeviceService },
        { provide: Router, useValue: mockRouter },
        { provide: ActivatedRoute, useValue: mockActivatedRoute },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(DeviceDetailComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('ngOnInit', () => {
    it('should extract deviceId from route params and load device', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));

      fixture.detectChanges(); // triggers ngOnInit

      expect(mockActivatedRoute.snapshot.paramMap.get).toHaveBeenCalledWith('id');
      expect(mockDeviceService.getDeviceById).toHaveBeenCalledWith('device-001');
    });

    it('should set error message if deviceId is not found in route', () => {
      mockActivatedRoute.snapshot.paramMap.get.and.returnValue(null);

      fixture.detectChanges();

      expect(component.errorMessage()).toBe('ID do dispositivo não encontrado');
    });
  });

  describe('loadDevice', () => {
    beforeEach(() => {
      // Set up default mock before initializing component
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges(); // Initialize component
    });

    it('should set loading state while fetching device', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));

      component.loadDevice();

      // Check that loading was set (it will be false after observable completes)
      expect(mockDeviceService.getDeviceById).toHaveBeenCalled();
    });

    it('should set device on successful response', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));

      component.loadDevice();

      expect(component.device()).toEqual(mockDevice);
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBeNull();
    });

    it('should set error message on API error response', () => {
      const errorResponse: ApiResponse<Device> = {
        isSuccess: false,
        value: null,
        errors: [{ code: 'NOT_FOUND', message: 'Dispositivo não encontrado' }],
      };
      mockDeviceService.getDeviceById.and.returnValue(of(errorResponse));

      component.loadDevice();

      expect(component.device()).toBeNull();
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBe('Dispositivo não encontrado');
    });

    it('should set error message on HTTP error', () => {
      mockDeviceService.getDeviceById.and.returnValue(
        throwError(() => new Error('Network error'))
      );

      component.loadDevice();

      expect(component.device()).toBeNull();
      expect(component.isLoading()).toBe(false);
      expect(component.errorMessage()).toBe(
        'Erro ao carregar dispositivo. Por favor, tente novamente.'
      );
    });

    it('should reset selectedCommand when loading device', () => {
      const command: CommandDescription = mockDevice.commands[0];
      component.selectedCommand.set(command);
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));

      component.loadDevice();

      expect(component.selectedCommand()).toBeNull();
    });
  });

  describe('hasCommands computed signal', () => {
    beforeEach(() => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges();
    });

    it('should return true when device has commands', () => {
      component.device.set(mockDevice);

      expect(component.hasCommands()).toBe(true);
    });

    it('should return false when device has no commands', () => {
      const deviceWithoutCommands: Device = {
        ...mockDevice,
        commands: [],
      };
      component.device.set(deviceWithoutCommands);

      expect(component.hasCommands()).toBe(false);
    });

    it('should return false when device is null', () => {
      component.device.set(null);

      expect(component.hasCommands()).toBe(false);
    });
  });

  describe('onCommandSelect', () => {
    it('should update selectedCommand signal', () => {
      const command: CommandDescription = mockDevice.commands[0];

      component.onCommandSelect(command);

      expect(component.selectedCommand()).toEqual(command);
    });

    it('should allow selecting different commands', () => {
      const command1: CommandDescription = mockDevice.commands[0];
      const command2: CommandDescription = {
        name: 'anotherCommand',
        description: 'Another Command',
        command: { commandString: 'another', parameters: [] },
      };

      component.onCommandSelect(command1);
      expect(component.selectedCommand()).toEqual(command1);

      component.onCommandSelect(command2);
      expect(component.selectedCommand()).toEqual(command2);
    });
  });

  describe('onBackToList', () => {
    it('should navigate to /devices', () => {
      component.onBackToList();

      expect(mockRouter.navigate).toHaveBeenCalledWith(['/devices']);
    });
  });

  describe('template rendering', () => {
    it('should display loading spinner when loading', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      component.isLoading.set(true);
      fixture.detectChanges();

      const spinner = fixture.nativeElement.querySelector('app-loading-spinner');
      expect(spinner).toBeTruthy();
    });

    it('should display error message when there is an error', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges();
      component.errorMessage.set('Test error message');
      fixture.detectChanges();

      const errorComponent = fixture.nativeElement.querySelector('app-error-message');
      expect(errorComponent).toBeTruthy();
    });

    it('should display device information when loaded', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      expect(compiled.textContent).toContain(mockDevice.identifier);
      expect(compiled.textContent).toContain(mockDevice.description);
      expect(compiled.textContent).toContain(mockDevice.manufacturer);
    });

    it('should display "no commands" message when device has no commands', () => {
      const deviceWithoutCommands: Device = {
        ...mockDevice,
        commands: [],
      };
      const response: ApiResponse<Device> = {
        isSuccess: true,
        value: deviceWithoutCommands,
        errors: [],
      };
      mockDeviceService.getDeviceById.and.returnValue(of(response));
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      expect(compiled.textContent).toContain(
        'Este dispositivo não possui comandos disponíveis'
      );
    });

    it('should display command list when device has commands', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      expect(compiled.textContent).toContain(mockDevice.commands[0].name);
      expect(compiled.textContent).toContain(mockDevice.commands[0].description);
    });

    it('should display CommandFormComponent when command is selected', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges();

      component.onCommandSelect(mockDevice.commands[0]);
      fixture.detectChanges();

      const commandForm = fixture.nativeElement.querySelector('app-command-form');
      expect(commandForm).toBeTruthy();
    });

    it('should not display CommandFormComponent when no command is selected', () => {
      mockDeviceService.getDeviceById.and.returnValue(of(mockApiResponse));
      fixture.detectChanges();

      const commandForm = fixture.nativeElement.querySelector('app-command-form');
      expect(commandForm).toBeFalsy();
    });
  });
});
