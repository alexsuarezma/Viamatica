import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { LoginComponent } from './login/login.component';
import { AccountComponent } from './account.component';
import { anonymousOnlyGuard } from './anonymous-only.guard';

@NgModule({
    imports: [
        RouterModule.forChild([
            {
                path: '',
                component: AccountComponent,
                children: [
                    { path: 'login', component: LoginComponent },
                    {
                        path: 'forgot-password',
                        canActivate: [anonymousOnlyGuard],
                        loadComponent: () => import('./forgot-password/forgot-password.component').then((m) => m.ForgotPasswordComponent)
                    },
                    {
                        path: 'reset-password',
                        loadComponent: () => import('./reset-password/reset-password.component').then((m) => m.ResetPasswordComponent)
                    }
                ]
            }
        ])
    ],
    exports: [
        RouterModule
    ]
})
export class AccountRoutingModule { }
