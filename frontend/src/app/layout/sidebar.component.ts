import { Component, ChangeDetectionStrategy, Injector } from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { AppAuthService } from '@shared/auth/app-auth.service';
import { TokenAuthServiceProxy } from '@shared/service-proxies/service-proxies';

@Component({
  // tslint:disable-next-line:component-selector
  selector: 'sidebar',
  templateUrl: './sidebar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SidebarComponent extends AppComponentBase {
  constructor(injector: Injector, private _authService: AppAuthService, private _tokenAuth: TokenAuthServiceProxy) {
    super(injector);
  }

  get fullName(): string {
    const user = this.appSession.user;
    return user ? `${user.name} ${user.surname}` : '';
  }

  get userName(): string {
    return this.appSession.user?.userName;
  }

  /** Iniciales para el avatar (nombre + apellido). */
  get initials(): string {
    const user = this.appSession.user;
    if (!user) {
      return '';
    }
    return `${user.name?.charAt(0) ?? ''}${user.surname?.charAt(0) ?? ''}`.toUpperCase();
  }

  get emailAddress(): string {
    return this.appSession.user?.emailAddress;
  }

  /** Logout real (cierra el UserSession y la sesión de punto en el servidor) y luego limpia el token local. */
  logout(): void {
    this._tokenAuth.logout().subscribe({
      complete: () => this._authService.logout(),
      error: () => this._authService.logout()
    });
  }
}
