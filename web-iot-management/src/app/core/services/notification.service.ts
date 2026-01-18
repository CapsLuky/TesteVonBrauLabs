import { Injectable, signal } from '@angular/core';
import { Notification } from '../../shared/models/notification.model';

/**
 * Notification service managing toast notifications using Angular signals.
 * Displays success, error, and info messages with auto-removal after timeout.
 * Limits maximum simultaneous notifications to prevent UI clutter.
 */
@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private readonly MAX_NOTIFICATIONS = 3;
  private readonly NOTIFICATION_TIMEOUT = 5000; // 5 seconds

  // Private writable signal
  private readonly _notifications = signal<Notification[]>([]);

  // Public readonly signal
  readonly notifications = this._notifications.asReadonly();

  /**
   * Displays a success notification
   * @param message - Success message to display
   */
  success(message: string): void {
    this.addNotification('success', message);
  }

  /**
   * Displays an error notification
   * @param message - Error message to display
   */
  error(message: string): void {
    this.addNotification('error', message);
  }

  /**
   * Displays an info notification
   * @param message - Info message to display
   */
  info(message: string): void {
    this.addNotification('info', message);
  }

  /**
   * Removes a notification by ID
   * @param id - Unique identifier of the notification to remove
   */
  remove(id: string): void {
    this._notifications.update(notifications =>
      notifications.filter(n => n.id !== id)
    );
  }

  /**
   * Adds a notification to the array with auto-removal
   * Limits to MAX_NOTIFICATIONS by removing oldest if necessary
   */
  private addNotification(type: 'success' | 'error' | 'info', message: string): void {
    const notification: Notification = {
      id: this.generateId(),
      type,
      message,
      timestamp: Date.now()
    };

    this._notifications.update(notifications => {
      // Add new notification
      let updated = [...notifications, notification];

      // Limit to MAX_NOTIFICATIONS by removing oldest
      if (updated.length > this.MAX_NOTIFICATIONS) {
        updated = updated.slice(updated.length - this.MAX_NOTIFICATIONS);
      }

      return updated;
    });

    // Auto-remove after timeout
    setTimeout(() => {
      this.remove(notification.id);
    }, this.NOTIFICATION_TIMEOUT);
  }

  /**
   * Generates a unique ID for notifications
   */
  private generateId(): string {
    return `${Date.now()}-${Math.random().toString(36).substring(2, 9)}`;
  }
}
