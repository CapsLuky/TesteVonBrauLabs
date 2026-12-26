import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { NotificationToastComponent } from './notification-toast.component';
import { NotificationService } from '../../../core/services/notification.service';
import { signal } from '@angular/core';
import { Notification } from '../../models/notification.model';

describe('NotificationToastComponent', () => {
  let component: NotificationToastComponent;
  let fixture: ComponentFixture<NotificationToastComponent>;
  let notificationService: import('vitest').Mocked<NotificationService>;

  beforeEach(async () => {
    // Create spy object for NotificationService
    const notificationServiceSpy = {
      remove: vi.fn(),
      ...{
        notifications: signal<Notification[]>([]),
      },
    };

    await TestBed.configureTestingModule({
      imports: [NotificationToastComponent],
      providers: [
        provideZonelessChangeDetection(),
        { provide: NotificationService, useValue: notificationServiceSpy },
      ],
    }).compileComponents();

    notificationService = TestBed.inject(
      NotificationService,
    ) as import('vitest').Mocked<NotificationService>;
    fixture = TestBed.createComponent(NotificationToastComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('Notification Display', () => {
    it('should display no notifications when array is empty', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const notifications = compiled.querySelectorAll('[role="alert"]');
      expect(notifications.length).toBe(0);
    });

    it('should display all notifications from the service', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Success message', timestamp: Date.now() },
        { id: '2', type: 'error', message: 'Error message', timestamp: Date.now() },
        { id: '3', type: 'info', message: 'Info message', timestamp: Date.now() },
      ];

      // Update the signal
      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notifications = compiled.querySelectorAll('[role="alert"]');
      expect(notifications.length).toBe(3);
    });

    it('should display correct message text for each notification', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Operation successful', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const messageElement = compiled.querySelector('p');
      expect(messageElement?.textContent?.trim()).toBe('Operation successful');
    });
  });

  describe('Notification Types', () => {
    it('should apply success styles for success notifications', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Success', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('bg-success-50')).toBe(true);
      expect(notification?.classList.contains('border-success-500')).toBe(true);
    });

    it('should apply error styles for error notifications', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'error', message: 'Error', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('bg-error-50')).toBe(true);
      expect(notification?.classList.contains('border-error-500')).toBe(true);
    });

    it('should apply info styles for info notifications', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'info', message: 'Info', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('bg-primary-50')).toBe(true);
      expect(notification?.classList.contains('border-primary-500')).toBe(true);
    });
  });

  describe('Close Functionality', () => {
    it('should call notificationService.remove when close button is clicked', () => {
      const mockNotifications: Notification[] = [
        { id: 'test-id', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const closeButton = compiled.querySelector('button') as HTMLButtonElement;
      closeButton.click();

      expect(notificationService.remove).toHaveBeenCalledWith('test-id');
    });

    it('should have touch-target class on close button for accessibility', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const closeButton = compiled.querySelector('button');
      expect(closeButton?.classList.contains('touch-target')).toBe(true);
    });
  });

  describe('Accessibility', () => {
    it('should have role="alert" on notification elements', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification).toBeTruthy();
    });

    it('should have aria-live="assertive" for error notifications', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'error', message: 'Error', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.getAttribute('aria-live')).toBe('assertive');
    });

    it('should have aria-live="polite" for success notifications', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Success', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.getAttribute('aria-live')).toBe('polite');
    });

    it('should have aria-label on close button', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test message', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const closeButton = compiled.querySelector('button');
      expect(closeButton?.getAttribute('aria-label')).toBe('Dismiss notification: Test message');
    });
  });

  describe('Styling and Animations', () => {
    it('should have fade-in animation class', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('fade-in')).toBe(true);
    });

    it('should have rounded-lg class for rounded corners', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('rounded-lg')).toBe(true);
    });

    it('should have shadow-card class for shadow', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('shadow-card')).toBe(true);
    });

    it('should have border-l-4 class for left border', () => {
      const mockNotifications: Notification[] = [
        { id: '1', type: 'success', message: 'Test', timestamp: Date.now() },
      ];

      (notificationService.notifications as any).set(mockNotifications);
      fixture.detectChanges();

      const compiled = fixture.nativeElement as HTMLElement;
      const notification = compiled.querySelector('[role="alert"]');
      expect(notification?.classList.contains('border-l-4')).toBe(true);
    });
  });

  describe('Responsive Design', () => {
    it('should have fixed positioning at top-right', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const container = compiled.querySelector('.fixed');
      expect(container?.classList.contains('top-4')).toBe(true);
      expect(container?.classList.contains('right-4')).toBe(true);
    });

    it('should have z-50 for proper layering', () => {
      const compiled = fixture.nativeElement as HTMLElement;
      const container = compiled.querySelector('.fixed');
      expect(container?.classList.contains('z-50')).toBe(true);
    });
  });

  describe('Helper Methods', () => {
    it('should return correct background class for success', () => {
      expect(component.getBackgroundClass('success')).toBe('bg-success-50 border-success-500');
    });

    it('should return correct background class for error', () => {
      expect(component.getBackgroundClass('error')).toBe('bg-error-50 border-error-500');
    });

    it('should return correct background class for info', () => {
      expect(component.getBackgroundClass('info')).toBe('bg-primary-50 border-primary-500');
    });

    it('should return correct text class for success', () => {
      expect(component.getTextClass('success')).toBe('text-success-800');
    });

    it('should return correct text class for error', () => {
      expect(component.getTextClass('error')).toBe('text-error-800');
    });

    it('should return correct text class for info', () => {
      expect(component.getTextClass('info')).toBe('text-primary-800');
    });

    it('should return correct icon for success', () => {
      expect(component.getIcon('success')).toBe('✓');
    });

    it('should return correct icon for error', () => {
      expect(component.getIcon('error')).toBe('✕');
    });

    it('should return correct icon for info', () => {
      expect(component.getIcon('info')).toBe('ℹ');
    });
  });
});
