import { Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';

/** Planes (F4-09). Cada ruta lleva canMatch + canActivate: [permissionGuard] y data.permission. */
export const MEMBERSHIPS_ROUTES: Routes = [
  {
    path: 'plans',
    loadComponent: () => import('./plans/plans.component').then((m) => m.PlansComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Memberships.Plans' }
  }
];
