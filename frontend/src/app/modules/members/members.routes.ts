import { Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';

/** Socios (F4-08). Cada ruta lleva canMatch + canActivate: [permissionGuard] y data.permission. */
export const MEMBERS_ROUTES: Routes = [
  {
    path: '',
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Members.Members' },
    loadComponent: () => import('./members/members.component').then((m) => m.MembersComponent)
  }
];
