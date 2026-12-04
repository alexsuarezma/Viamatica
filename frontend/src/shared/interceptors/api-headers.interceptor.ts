import { HttpEvent, HttpHandler, HttpInterceptor, HttpRequest } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export const CLIENT_APP_NAME = 'viamatica-web';
export const DEFAULT_ACCEPT_LANGUAGE = 'es-EC';

function newCorrelationId(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  // Respaldo para contextos no seguros (http sin localhost)
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    return (c === 'x' ? r : (r & 0x3) | 0x8).toString(16);
  });
}

/** Agrega X-Correlation-Id (uno por request), X-Client-App y Accept-Language. */
@Injectable()
export class ApiHeadersInterceptor implements HttpInterceptor {
  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    return next.handle(
      request.clone({
        setHeaders: {
          'X-Correlation-Id': newCorrelationId(),
          'X-Client-App': CLIENT_APP_NAME,
          'Accept-Language': DEFAULT_ACCEPT_LANGUAGE
        }
      })
    );
  }
}
