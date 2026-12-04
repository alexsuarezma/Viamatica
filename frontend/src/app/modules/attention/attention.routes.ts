import { Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';

/** Puntos y asignación (F4-05), turnos (F4-06) y atención al socio (F4-07). Cada ruta lleva canMatch + canActivate: [permissionGuard] y data.permission. */
export const ATTENTION_ROUTES: Routes = [
  {
    path: 'front-desks',
    loadComponent: () => import('./front-desks/front-desks.component').then((m) => m.FrontDesksComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Attention.FrontDesks' }
  },
  {
    path: 'desk-assignments',
    loadComponent: () => import('./desk-assignments/desk-assignments.component').then((m) => m.DeskAssignmentsComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Attention.DeskAssignments' }
  },
  {
    path: 'tickets',
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Attention.Tickets' },
    loadComponent: () => import('./tickets/tickets.component').then((m) => m.TicketsComponent)
  },
  {
    path: 'service',
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission: 'Pages.Attention.Attentions' },
    loadComponent: () => import('./service/attention-service.component').then((m) => m.AttentionServiceComponent)
  }
];
