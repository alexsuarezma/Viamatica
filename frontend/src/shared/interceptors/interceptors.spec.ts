import { HTTP_INTERCEPTORS, HttpClient, HttpContext, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ApiHeadersInterceptor } from './api-headers.interceptor';
import { SKIP_LOADING } from './http-context-tokens';
import { LoadingInterceptor } from './loading.interceptor';
import { LoadingService } from './loading.service';

describe('LoadingService', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideExperimentalZonelessChangeDetection()] });
  });

  it('cuenta requests en vuelo y nunca baja de cero', () => {
    const loading = TestBed.inject(LoadingService);
    expect(loading.isLoading()).toBeFalse();
    loading.start();
    loading.start();
    expect(loading.pending()).toBe(2);
    expect(loading.isLoading()).toBeTrue();
    loading.stop();
    loading.stop();
    loading.stop();
    expect(loading.pending()).toBe(0);
    expect(loading.isLoading()).toBeFalse();
  });
});

describe('Interceptores HTTP', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let loading: LoadingService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideExperimentalZonelessChangeDetection(),
        provideHttpClient(withInterceptorsFromDi()),
        provideHttpClientTesting(),
        { provide: HTTP_INTERCEPTORS, useClass: ApiHeadersInterceptor, multi: true },
        { provide: HTTP_INTERCEPTORS, useClass: LoadingInterceptor, multi: true }
      ]
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
    loading = TestBed.inject(LoadingService);
  });

  afterEach(() => controller.verify());

  describe('ApiHeadersInterceptor', () => {
    it('agrega X-Correlation-Id, X-Client-App y Accept-Language', () => {
      http.get('/api/x').subscribe();
      const req = controller.expectOne('/api/x');
      expect(req.request.headers.get('X-Client-App')).toBe('viamatica-web');
      expect(req.request.headers.get('Accept-Language')).toBe('es-EC');
      expect(req.request.headers.get('X-Correlation-Id')).toMatch(/^[0-9a-f-]{36}$/i);
      req.flush({});
    });

    it('usa un correlation id distinto por request', () => {
      http.get('/api/a').subscribe();
      http.get('/api/b').subscribe();
      const a = controller.expectOne('/api/a');
      const b = controller.expectOne('/api/b');
      expect(a.request.headers.get('X-Correlation-Id')).not.toBe(b.request.headers.get('X-Correlation-Id'));
      a.flush({});
      b.flush({});
    });
  });

  describe('LoadingInterceptor', () => {
    it('incrementa mientras la request está en vuelo y decrementa al terminar', () => {
      http.get('/api/x').subscribe();
      expect(loading.isLoading()).toBeTrue();
      controller.expectOne('/api/x').flush({});
      expect(loading.isLoading()).toBeFalse();
    });

    it('decrementa también cuando la request falla', () => {
      http.get('/api/x').subscribe({ error: () => undefined });
      expect(loading.pending()).toBe(1);
      controller.expectOne('/api/x').flush('boom', { status: 500, statusText: 'Server Error' });
      expect(loading.pending()).toBe(0);
    });

    it('ignora requests marcadas con SKIP_LOADING', () => {
      http.get('/api/heartbeat', { context: new HttpContext().set(SKIP_LOADING, true) }).subscribe();
      expect(loading.isLoading()).toBeFalse();
      controller.expectOne('/api/heartbeat').flush({});
    });

    it('ignora SignalR', () => {
      http.get('/signalr/negotiate').subscribe();
      expect(loading.isLoading()).toBeFalse();
      controller.expectOne('/signalr/negotiate').flush({});
    });
  });
});
