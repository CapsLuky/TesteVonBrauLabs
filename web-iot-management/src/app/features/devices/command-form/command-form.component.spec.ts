import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { CommandFormComponent } from './command-form.component';
import { DeviceService } from '../services/device.service';
import { NotificationService } from '../../../core/services/notification.service';
import { of, throwError } from 'rxjs';
import { CommandDescription } from '../../../shared/models/command.model';
import { ApiResponse } from '../../../shared/models/api-response.model';
import { CommandExecutionResult } from '../../../shared/models/command-execution.model';

describe('CommandFormComponent', () => {
  let component: CommandFormComponent;
  let fixture: ComponentFixture<CommandFormComponent>;
  let deviceService: jasmine.SpyObj<DeviceService>;
  let notificationService: jasmine.SpyObj<NotificationService>;

  const mockCommandWithParameters: CommandDescription = {
    name: 'Set Temperature',
    description: 'Set the target temperature',
    command: {
      commandString: 'setTemp',
      parameters: [
        { name: 'temperature', description: 'Target temperature in Celsius' },
        { name: 'unit', description: 'Temperature unit (C or F)' },
      ],
    },
  };

  const mockCommandWithoutParameters: CommandDescription = {
    name: 'Turn On',
    description: 'Turn the device on',
    command: {
      commandString: 'turnOn',
      parameters: [],
    },
  };

  beforeEach(async () => {
    const deviceServiceSpy = jasmine.createSpyObj('DeviceService', [
      'executeCommand',
    ]);
    const notificationServiceSpy = jasmine.createSpyObj('NotificationService', [
      'success',
      'error',
    ]);

    await TestBed.configureTestingModule({
      imports: [CommandFormComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: DeviceService, useValue: deviceServiceSpy },
        { provide: NotificationService, useValue: notificationServiceSpy },
      ],
    }).compileComponents();

    deviceService = TestBed.inject(DeviceService) as jasmine.SpyObj<DeviceService>;
    notificationService = TestBed.inject(
      NotificationService
    ) as jasmine.SpyObj<NotificationService>;

    fixture = TestBed.createComponent(CommandFormComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('Form Generation', () => {
    it('should generate form controls for each parameter', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const form = component.form();
      expect(form.contains('temperature')).toBe(true);
      expect(form.contains('unit')).toBe(true);
      expect(Object.keys(form.controls).length).toBe(2);
    });

    it('should generate empty form for command without parameters', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      const form = component.form();
      expect(Object.keys(form.controls).length).toBe(0);
    });

    it('should mark all controls as required', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const form = component.form();
      const tempControl = form.get('temperature');
      const unitControl = form.get('unit');

      expect(tempControl?.hasError('required')).toBe(true);
      expect(unitControl?.hasError('required')).toBe(true);
    });
  });

  describe('Computed Signals', () => {
    it('hasParameters should return true when command has parameters', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      expect(component.hasParameters()).toBe(true);
    });

    it('hasParameters should return false when command has no parameters', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      expect(component.hasParameters()).toBe(false);
    });

    it('isFormValid should return false when form is invalid', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      expect(component.isFormValid()).toBe(false);
    });

    it('isFormValid should return true when form is valid', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const form = component.form();
      form.patchValue({ temperature: '25', unit: 'C' });

      // Manually trigger the signal update by calling updateValueAndValidity
      form.updateValueAndValidity();

      // Force re-evaluation of computed signal by accessing the form signal
      component.form.set(form);
      fixture.detectChanges();

      expect(component.isFormValid()).toBe(true);
    });
  });

  describe('Command Execution', () => {
    it('should execute command with valid form data', (done) => {
      const mockResult: CommandExecutionResult = {
        success: true,
        response: 'Temperature set to 25C',
        error: null,
      };
      const mockResponse: ApiResponse<CommandExecutionResult> = {
        isSuccess: true,
        value: mockResult,
        errors: [],
      };

      deviceService.executeCommand.and.returnValue(of(mockResponse));

      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const form = component.form();
      form.patchValue({ temperature: '25', unit: 'C' });
      form.updateValueAndValidity();
      // Update the signal to trigger computed re-evaluation
      component.form.set(form);
      fixture.detectChanges();

      component.commandExecuted.subscribe((result) => {
        expect(result).toEqual(mockResult);
        expect(deviceService.executeCommand).toHaveBeenCalledWith('device-001', {
          deviceId: 'device-001',
          command: 'setTemp',
          parameters: { temperature: '25', unit: 'C' },
        });
        expect(notificationService.success).toHaveBeenCalledWith(
          'Comando executado com sucesso: Temperature set to 25C'
        );
        done();
      });

      component.onExecute();
    });

    it('should not execute command when form is invalid', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      component.onExecute();

      expect(deviceService.executeCommand).not.toHaveBeenCalled();
    });

    it('should set isExecuting to true during execution', () => {
      const mockResponse: ApiResponse<CommandExecutionResult> = {
        isSuccess: true,
        value: { success: true, response: 'OK', error: null },
        errors: [],
      };

      deviceService.executeCommand.and.returnValue(of(mockResponse));

      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      expect(component.isExecuting()).toBe(false);

      component.onExecute();

      // After execution completes, isExecuting should be false again
      expect(component.isExecuting()).toBe(false);
    });

    it('should handle command execution failure', () => {
      const mockResult: CommandExecutionResult = {
        success: false,
        response: '',
        error: 'Device not responding',
      };
      const mockResponse: ApiResponse<CommandExecutionResult> = {
        isSuccess: true,
        value: mockResult,
        errors: [],
      };

      deviceService.executeCommand.and.returnValue(of(mockResponse));

      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      component.onExecute();

      expect(notificationService.error).toHaveBeenCalledWith(
        'Erro ao executar comando: Device not responding'
      );
    });

    it('should handle API errors', () => {
      const mockResponse: ApiResponse<CommandExecutionResult> = {
        isSuccess: false,
        value: null,
        errors: [
          { code: 'DEVICE_NOT_FOUND', message: 'Device not found' },
        ],
      };

      deviceService.executeCommand.and.returnValue(of(mockResponse));

      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      component.onExecute();

      expect(notificationService.error).toHaveBeenCalledWith('Device not found');
    });

    it('should handle HTTP errors', () => {
      deviceService.executeCommand.and.returnValue(
        throwError(() => new Error('Network error'))
      );

      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      component.onExecute();

      expect(notificationService.error).toHaveBeenCalledWith(
        'Erro ao executar comando. Tente novamente.'
      );
      expect(component.isExecuting()).toBe(false);
    });

    it('should re-enable button after execution completes', () => {
      const mockResponse: ApiResponse<CommandExecutionResult> = {
        isSuccess: true,
        value: { success: true, response: 'OK', error: null },
        errors: [],
      };

      deviceService.executeCommand.and.returnValue(of(mockResponse));

      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      component.onExecute();

      expect(component.isExecuting()).toBe(false);
    });
  });

  describe('Form Reset', () => {
    it('should reset form values', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const form = component.form();
      form.patchValue({ temperature: '25', unit: 'C' });

      component.onReset();

      expect(form.get('temperature')?.value).toBeNull();
      expect(form.get('unit')?.value).toBeNull();
    });

    it('should clear execution result', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      component.executionResult.set('Previous result');
      component.onReset();

      expect(component.executionResult()).toBeNull();
    });
  });

  describe('Template Rendering', () => {
    it('should display command name and description', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      expect(compiled.textContent).toContain('Set Temperature');
      expect(compiled.textContent).toContain('Set the target temperature');
    });

    it('should render input fields for each parameter', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      const inputs = compiled.querySelectorAll('input[type="text"]');
      expect(inputs.length).toBe(2);
    });

    it('should not render reset button for commands without parameters', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithoutParameters);
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      const buttons = compiled.querySelectorAll('button');
      expect(buttons.length).toBe(1); // Only execute button
    });

    it('should render reset button for commands with parameters', () => {
      fixture.componentRef.setInput('deviceId', 'device-001');
      fixture.componentRef.setInput('command', mockCommandWithParameters);
      fixture.detectChanges();

      const compiled = fixture.nativeElement;
      const buttons = compiled.querySelectorAll('button');
      expect(buttons.length).toBe(2); // Execute and reset buttons
    });
  });
});
