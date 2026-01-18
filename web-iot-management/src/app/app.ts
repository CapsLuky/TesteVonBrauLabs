import { Component, ChangeDetectionStrategy } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { NotificationToastComponent } from './shared/components/notification-toast/notification-toast.component';

/**
 * AppComponent is the root component of the IoT Device Management application.
 * It provides the main layout with router outlet for navigation and global notification toast.
 *
 * Requirements: 7.1, 7.2, 7.3, 10.1, 10.4
 */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, NotificationToastComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class App {}
