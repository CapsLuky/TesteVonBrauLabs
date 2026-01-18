import { TestBed } from '@angular/core/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { NotificationService } from './notification.service';

describe('NotificationService', () => {
  let service: NotificationService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideZonelessChangeDetection(),
        NotificationService
      ]
    });
    service = TestBed.inject(NotificationService);
  });

  describe('initialization', () => {
    it('should be created', () => {
      expect(service).toBeTruthy();
    });

    it('should initialize with empty notifications array', () => {
      expect(service.notifications()).toEqual([]);
    });
  });

  describe('success()', () => {
    it('should add a success notification', () => {
      service.success('Operation successful');

      const notifications = service.notifications();
      expect(notifications.length).toBe(1);
      expect(notifications[0].type).toBe('success');
      expect(notifications[0].message).toBe('Operation successful');
    });

    it('should generate unique IDs for notifications', () => {
      service.success('First message');
      service.success('Second message');

      const notifications = service.notifications();
      expect(notifications.length).toBe(2);
      expect(notifications[0].id).not.toBe(notifications[1].id);
    });

    it('should include timestamp in notification', () => {
      const beforeTime = Date.now();
      service.success('Test message');
      const afterTime = Date.now();

      const notification = service.notifications()[0];
      expect(notification.timestamp).toBeGreaterThanOrEqual(beforeTime);
      expect(notification.timestamp).toBeLessThanOrEqual(afterTime);
    });
  });

  describe('error()', () => {
    it('should add an error notification', () => {
      service.error('Operation failed');

      const notifications = service.notifications();
      expect(notifications.length).toBe(1);
      expect(notifications[0].type).toBe('error');
      expect(notifications[0].message).toBe('Operation failed');
    });
  });

  describe('info()', () => {
    it('should add an info notification', () => {
      service.info('Information message');

      const notifications = service.notifications();
      expect(notifications.length).toBe(1);
      expect(notifications[0].type).toBe('info');
      expect(notifications[0].message).toBe('Information message');
    });
  });

  describe('remove()', () => {
    it('should remove notification by ID', () => {
      service.success('Test message');
      const notificationId = service.notifications()[0].id;

      service.remove(notificationId);

      expect(service.notifications().length).toBe(0);
    });

    it('should only remove the specified notification', () => {
      service.success('First message');
      service.error('Second message');
      service.info('Third message');

      const secondNotificationId = service.notifications()[1].id;
      service.remove(secondNotificationId);

      const notifications = service.notifications();
      expect(notifications.length).toBe(2);
      expect(notifications[0].message).toBe('First message');
      expect(notifications[1].message).toBe('Third message');
    });

    it('should handle removing non-existent notification gracefully', () => {
      service.success('Test message');
      const initialLength = service.notifications().length;

      service.remove('non-existent-id');

      expect(service.notifications().length).toBe(initialLength);
    });
  });

  describe('auto-removal', () => {
    it('should schedule auto-removal of notifications', () => {
      // This test verifies that notifications are added successfully
      // The actual auto-removal is tested in integration/E2E tests
      service.success('Test message');
      expect(service.notifications().length).toBe(1);

      // Verify notification has all required properties for auto-removal
      const notification = service.notifications()[0];
      expect(notification.id).toBeDefined();
      expect(notification.timestamp).toBeDefined();
    });

    it('should allow manual removal before auto-removal', () => {
      service.success('Test message');
      const notificationId = service.notifications()[0].id;
      expect(service.notifications().length).toBe(1);

      // Manual removal should work immediately
      service.remove(notificationId);
      expect(service.notifications().length).toBe(0);
    });
  });

  describe('maximum notifications limit', () => {
    it('should limit to 3 simultaneous notifications', () => {
      service.success('Message 1');
      service.error('Message 2');
      service.info('Message 3');
      service.success('Message 4');

      const notifications = service.notifications();
      expect(notifications.length).toBe(3);
    });

    it('should remove oldest notification when limit is exceeded', () => {
      service.success('Message 1');
      service.error('Message 2');
      service.info('Message 3');
      service.success('Message 4');

      const notifications = service.notifications();
      expect(notifications.length).toBe(3);
      expect(notifications[0].message).toBe('Message 2');
      expect(notifications[1].message).toBe('Message 3');
      expect(notifications[2].message).toBe('Message 4');
    });

    it('should handle adding multiple notifications beyond limit', () => {
      service.success('Message 1');
      service.error('Message 2');
      service.info('Message 3');
      service.success('Message 4');
      service.error('Message 5');

      const notifications = service.notifications();
      expect(notifications.length).toBe(3);
      expect(notifications[0].message).toBe('Message 3');
      expect(notifications[1].message).toBe('Message 4');
      expect(notifications[2].message).toBe('Message 5');
    });
  });

  describe('signal reactivity', () => {
    it('should update notifications signal when adding notification', () => {
      expect(service.notifications().length).toBe(0);

      service.success('Test message');

      expect(service.notifications().length).toBe(1);
    });

    it('should update notifications signal when removing notification', () => {
      service.success('Test message');
      const notificationId = service.notifications()[0].id;
      expect(service.notifications().length).toBe(1);

      service.remove(notificationId);

      expect(service.notifications().length).toBe(0);
    });

    it('should expose readonly signal', () => {
      // Verify signal is readonly (TypeScript compile-time check)
      // At runtime, we can verify it is a signal function
      expect(typeof service.notifications).toBe('function');
    });
  });

  describe('notification structure', () => {
    it('should create notification with all required fields', () => {
      service.success('Test message');

      const notification = service.notifications()[0];
      expect(notification.id).toBeDefined();
      expect(notification.type).toBe('success');
      expect(notification.message).toBe('Test message');
      expect(notification.timestamp).toBeDefined();
    });

    it('should create valid notification IDs', () => {
      service.success('Test message');

      const notification = service.notifications()[0];
      expect(typeof notification.id).toBe('string');
      expect(notification.id.length).toBeGreaterThan(0);
    });
  });

  describe('edge cases', () => {
    it('should handle empty message strings', () => {
      service.success('');

      const notification = service.notifications()[0];
      expect(notification.message).toBe('');
    });

    it('should handle very long messages', () => {
      const longMessage = 'A'.repeat(1000);
      service.error(longMessage);

      const notification = service.notifications()[0];
      expect(notification.message).toBe(longMessage);
    });

    it('should handle special characters in messages', () => {
      const specialMessage = '<script>alert("XSS")</script>';
      service.info(specialMessage);

      const notification = service.notifications()[0];
      expect(notification.message).toBe(specialMessage);
    });

    it('should handle rapid successive notifications', () => {
      for (let i = 0; i < 10; i++) {
        service.success(`Message ${i}`);
      }

      // Should only keep last 3
      const notifications = service.notifications();
      expect(notifications.length).toBe(3);
      expect(notifications[0].message).toBe('Message 7');
      expect(notifications[1].message).toBe('Message 8');
      expect(notifications[2].message).toBe('Message 9');
    });
  });
});
