import { Component, ChangeDetectionStrategy, inject } from '@angular/core';
import { NotificationService } from '../../../core/services/notification.service';

/**
 * NotificationToastComponent displays toast notifications from the NotificationService.
 * Supports multiple notification types (success, error, info) with animations and manual dismissal.
 * Uses Tailwind CSS for styling and positioning.
 */
@Component({
  selector: 'app-notification-toast',
  templateUrl: './notification-toast.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class NotificationToastComponent {
  private readonly notificationService = inject(NotificationService);

  // Expose notifications signal from service
  readonly notifications = this.notificationService.notifications;

  /**
   * Removes a notification manually
   * @param id - Unique identifier of the notification to remove
   */
  onClose(id: string): void {
    this.notificationService.remove(id);
  }

  /**
   * Returns the appropriate background color class based on notification type
   * @param type - Notification type (success, error, info)
   */
  getBackgroundClass(type: 'success' | 'error' | 'info'): string {
    switch (type) {
      case 'success':
        return 'bg-success-50 border-success-500';
      case 'error':
        return 'bg-error-50 border-error-500';
      case 'info':
        return 'bg-primary-50 border-primary-500';
    }
  }

  /**
   * Returns the appropriate text color class based on notification type
   * @param type - Notification type (success, error, info)
   */
  getTextClass(type: 'success' | 'error' | 'info'): string {
    switch (type) {
      case 'success':
        return 'text-success-800';
      case 'error':
        return 'text-error-800';
      case 'info':
        return 'text-primary-800';
    }
  }

  /**
   * Returns the appropriate icon based on notification type
   * @param type - Notification type (success, error, info)
   */
  getIcon(type: 'success' | 'error' | 'info'): string {
    switch (type) {
      case 'success':
        return '✓';
      case 'error':
        return '✕';
      case 'info':
        return 'ℹ';
    }
  }
}
