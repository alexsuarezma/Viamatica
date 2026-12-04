import { HttpErrorResponse, HttpEvent, HttpHandler, HttpInterceptor, HttpRequest } from '@angular/common/http';
import { Injectable, Injector } from '@angular/core';
import { LocalizationService } from 'abp-ng2-module';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AppConsts } from '@shared/AppConsts';
import { redirectToLogin } from '@shared/auth/return-url';

/**
 * Respaldo para errores que `AbpHttpInterceptor` NO procesa (cuerpo que no es Blob: `HttpClient` directo, uploads).
 * Los errores Blob (proxies NSwag) los resuelve Abp: el 401 lo centraliza `AppHttpConfigurationService`
 * y el 403 ya muestra su mensaje, por lo que aquí se ignoran para no duplicar.
 *  - 401: limpia la sesión y va al login con `returnUrl` (misma función que `AppHttpConfigurationService`).
 *  - 403: mensaje localizado.
 * Va registrado antes que `AbpHttpInterceptor`, de modo que ve el error después de que Abp lo procese.
 */
@Injectable()
export class AuthErrorInterceptor implements HttpInterceptor {
  constructor(private readonly injector: Injector) {}

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    return next.handle(request).pipe(
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && !(error.error instanceof Blob)) {
          if (error.status === 401 && !this.isLoginRequest(request)) {
            redirectToLogin();
          } else if (error.status === 403) {
            this.onForbidden();
          }
        }
        return throwError(() => error);
      })
    );
  }

  private isLoginRequest(request: HttpRequest<unknown>): boolean {
    return request.url.includes('/TokenAuth/Authenticate');
  }

  private onForbidden(): void {
    const text =
      this.injector.get(LocalizationService).localize('AccessDeniedMessage', AppConsts.localization.defaultLocalizationSourceName) ||
      'AccessDeniedMessage';
    abp.notify.error(text);
  }
}
