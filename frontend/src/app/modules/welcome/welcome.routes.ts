import { Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';

/** Bienvenida (F4-03): cualquier usuario autenticado. Sin `data.permission`, el guard sólo exige sesión. */
export const WELCOME_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./welcome-summary/welcome-summary.component').then((m) => m.WelcomeSummaryComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard]
  }
];
