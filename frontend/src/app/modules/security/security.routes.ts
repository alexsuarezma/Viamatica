import { Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';

/** Usuarios (F4-04) y roles (plantilla). Cada ruta lleva canMatch + canActivate: [permissionGuard] y data.permission. */
export const SECURITY_ROUTES: Routes = [
  {
    path: 'users',
    loadComponent: () => import('./users/users.component').then((m) => m.UsersComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Security.Users' }
  },
  {
    path: 'roles',
    loadChildren: () => import('../../roles/roles.module').then((m) => m.RolesModule),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Security.Roles' }
  }
];
