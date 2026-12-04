import { HttpEvent, HttpHandler, HttpInterceptor, HttpRequest } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { SKIP_LOADING } from './http-context-tokens';
import { LoadingService } from './loading.service';

/** Rutas que nunca cuentan para el loading aunque no lleven el token (SignalR). */
const SKIP_URL_FRAGMENTS = ['/signalr'];

@Injectable()
export class LoadingInterceptor implements HttpInterceptor {
  private readonly loading = inject(LoadingService);

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    if (request.context.get(SKIP_LOADING) || SKIP_URL_FRAGMENTS.some((f) => request.url.includes(f))) {
      return next.handle(request);
    }

    this.loading.start();
    return next.handle(request).pipe(finalize(() => this.loading.stop()));
  }
}
