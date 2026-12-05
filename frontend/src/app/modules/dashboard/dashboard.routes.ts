import { Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';

/** Dashboard del Admin (F5-04). Cada ruta lleva canMatch + canActivate: [permissionGuard] y data.permission. */
export const DASHBOARD_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./dashboard/dashboard.component').then((m) => m.DashboardComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Dashboard' }
  }
];
