import { Route, Routes } from '@angular/router';
import { permissionGuard } from '@shared/auth/permission.guard';
import { CatalogKind } from './models/catalog-definitions';

/** Una ruta por catálogo con el mismo componente; `data.catalog` elige la configuración. */
function catalogRoute(catalog: CatalogKind, permission: string): Route {
  return {
    path: catalog,
    loadComponent: () => import('./catalog-screen/catalog-screen.component').then((m) => m.CatalogScreenComponent),
    canMatch: [permissionGuard],
    canActivate: [permissionGuard],
    data: { permission, catalog }
  };
}

/** Catálogos (F4-09). Cada ruta lleva canMatch + canActivate: [permissionGuard] y data.permission. */
export const CATALOGS_ROUTES: Routes = [
  catalogRoute('user-statuses', 'Pages.Security.UserStatuses'),
  catalogRoute('attention-types', 'Pages.Attention.AttentionTypes'),
  catalogRoute('attention-statuses', 'Pages.Attention.AttentionStatuses'),
  catalogRoute('membership-statuses', 'Pages.Memberships.MembershipStatuses'),
  catalogRoute('payment-methods', 'Pages.Memberships.PaymentMethods')
];
