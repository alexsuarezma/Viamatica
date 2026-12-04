import { Injectable } from '@angular/core';
import { AbpHttpConfigurationService } from 'abp-ng2-module';
import { redirectToLogin } from '@shared/auth/return-url';

/**
 * Centraliza el manejo del 401 de `AbpHttpInterceptor` (que por defecto hace `location.href = '/'`):
 * limpia la sesión y va al login con `returnUrl`. Se provee en `root.module.ts` en lugar del servicio base.
 */
@Injectable({ providedIn: 'root' })
export class AppHttpConfigurationService extends AbpHttpConfigurationService {
  // Los parámetros del método base (promesa del mensaje, targetUrl) no se usan: se redirige siempre al login.
  override handleUnAuthorizedRequest(): void {
    redirectToLogin();
  }
}
