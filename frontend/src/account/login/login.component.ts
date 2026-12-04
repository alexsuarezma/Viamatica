import { Component, Injector } from '@angular/core';
import { NgForm } from '@angular/forms';
import { AbpSessionService } from 'abp-ng2-module';
import { AppComponentBase } from '@shared/app-component-base';
import { accountModuleAnimation } from '@shared/animations/routerTransition';
import { AppAuthService } from '@shared/auth/app-auth.service';

@Component({
  templateUrl: './login.component.html',
  animations: [accountModuleAnimation()]
})
export class LoginComponent extends AppComponentBase {
  submitting = false;
  showPassword = false;

  constructor(
    injector: Injector,
    public authService: AppAuthService,
    private _sessionService: AbpSessionService
  ) {
    super(injector);
  }

  get multiTenancySideIsTeanant(): boolean {
    return this._sessionService.tenantId > 0;
  }

  get isSelfRegistrationAllowed(): boolean {
    if (!this._sessionService.tenantId) {
      return false;
    }

    return true;
  }

  login(form: NgForm): void {
    // Validar los datos antes de consumir el servicio
    if (form.invalid) {
      form.control.markAllAsTouched();
      return;
    }

    this.submitting = true;
    this.authService.authenticate(() => (this.submitting = false));
  }

  forgotPassword(): void {
    this.message.info(this.l('ForgotPasswordInfo'), this.l('ForgotPassword'));
  }
}
