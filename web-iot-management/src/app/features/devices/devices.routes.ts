import { Routes } from '@angular/router';
import { DeviceListComponent } from './device-list/device-list.component';
import { DeviceDetailComponent } from './device-detail/device-detail.component';

/**
 * Devices feature routes
 */
export const devicesRoutes: Routes = [
  {
    path: '',
    component: DeviceListComponent,
  },
  {
    path: ':id',
    component: DeviceDetailComponent,
  },
];
