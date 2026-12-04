import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { AppRouteGuard } from '@shared/auth/auth-route-guard';
import { permissionGuard } from '@shared/auth/permission.guard';
import { AppComponent } from './app.component';

/** Rutas del backoffice por módulo (`modules/{modulo}/{modulo}.routes.ts`); los permisos se aplican en cada módulo. */
@NgModule({
    imports: [
        RouterModule.forChild([
            {
                path: '',
                component: AppComponent,
                canActivateChild: [AppRouteGuard],
                children: [
                    { path: '', pathMatch: 'full', redirectTo: 'welcome' },
                    { path: 'home', redirectTo: 'welcome' },
                    { path: 'welcome', loadChildren: () => import('./modules/welcome/welcome.routes').then((m) => m.WELCOME_ROUTES) },
                    { path: 'dashboard', loadChildren: () => import('./modules/dashboard/dashboard.routes').then((m) => m.DASHBOARD_ROUTES) },
                    { path: 'security', loadChildren: () => import('./modules/security/security.routes').then((m) => m.SECURITY_ROUTES) },
                    { path: 'attention', loadChildren: () => import('./modules/attention/attention.routes').then((m) => m.ATTENTION_ROUTES) },
                    { path: 'members', loadChildren: () => import('./modules/members/members.routes').then((m) => m.MEMBERS_ROUTES) },
                    { path: 'memberships', loadChildren: () => import('./modules/memberships/memberships.routes').then((m) => m.MEMBERSHIPS_ROUTES) },
                    { path: 'catalogs', loadChildren: () => import('./modules/catalogs/catalogs.routes').then((m) => m.CATALOGS_ROUTES) },
                    {
                        // Catálogo del design system para el chequeo de fidelidad (sólo quien administra roles)
                        path: 'design-system',
                        loadComponent: () =>
                            import('@shared/design-system/showcase/design-system-showcase.component').then(
                                (m) => m.DesignSystemShowcaseComponent
                            ),
                        canMatch: [permissionGuard],
                        canActivate: [permissionGuard],
                        data: { permission: 'Pages.Security.Roles' }
                    },
                    {
                        path: 'update-password',
                        loadChildren: () => import('./users/change-password/change-password.module').then((m) => m.ChangePasswordModule)
                    }
                ]
            }
        ])
    ],
    exports: [RouterModule]
})
export class AppRoutingModule { }