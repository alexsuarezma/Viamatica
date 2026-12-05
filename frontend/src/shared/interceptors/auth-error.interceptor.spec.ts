import { HTTP_INTERCEPTORS, HttpClient, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LocalizationService } from 'abp-ng2-module';
import { browserNavigation, buildLoginUrl, readReturnUrl, safeReturnUrl } from '@shared/auth/return-url';
import { AuthErrorInterceptor } from './auth-error.interceptor';

describe('AuthErrorInterceptor (401/403)', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let assign: jasmine.Spy;
  let notifyError: jasmine.Spy;
  let clearToken: jasmine.Spy;
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  const g = globalThis as any;
  let previousAbp: unknown;

  beforeEach(() => {
    previousAbp = g.abp;
    clearToken = jasmine.createSpy('clearToken');
    notifyError = jasmine.createSpy('notifyError');
    g.abp = { auth: { clearToken }, utils: { deleteCookie: () => undefined }, notify: { error: notifyError } };
    assign = spyOn(browserNavigation, 'assign');

    TestBed.configureTestingModule({
      providers: [
        provideExperimentalZonelessChangeDetection(),
        provideHttpClient(withInterceptorsFromDi()),
        provideHttpClientTesting(),
        { provide: LocalizationService, useValue: { localize: (key: string) => key } },
        { provide: HTTP_INTERCEPTORS, useClass: AuthErrorInterceptor, multi: true }
      ]
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    g.abp = previousAbp;
    controller.verify();
  });

  const blob = () => new Blob(['{}'], { type: 'application/json' });

  const fail = (status: number, body: unknown, url = '/api/x') => {
    const request = body instanceof Blob ? http.get(url, { responseType: 'blob' }) : http.get(url);
    request.subscribe({ error: () => undefined });
    controller.expectOne(url).flush(body, { status, statusText: 'err' });
  };

  it('401 sin Blob: limpia el token y navega al login', () => {
    fail(401, { message: 'x' });
    expect(clearToken).toHaveBeenCalled();
    expect(assign).toHaveBeenCalledTimes(1);
    expect(assign.calls.mostRecent().args[0]).toContain('/account/login');
  });

  it('401 con Blob: lo resuelve Abp (AppHttpConfigurationService), no se duplica', () => {
    fail(401, blob());
    expect(assign).not.toHaveBeenCalled();
    expect(clearToken).not.toHaveBeenCalled();
  });

  it('401 del login (credenciales inválidas) no redirige', () => {
    fail(401, { message: 'x' }, '/api/TokenAuth/Authenticate');
    expect(assign).not.toHaveBeenCalled();
  });

  it('403 sin Blob: muestra el mensaje localizado', () => {
    fail(403, { message: 'x' });
    expect(notifyError).toHaveBeenCalledWith('AccessDeniedMessage');
  });

  it('403 con Blob: no duplica el mensaje de Abp', () => {
    fail(403, blob());
    expect(notifyError).not.toHaveBeenCalled();
  });
});

describe('returnUrl', () => {
  it('buildLoginUrl conserva rutas internas y descarta las inseguras', () => {
    expect(buildLoginUrl('/app/users?x=1')).toBe('/account/login?returnUrl=' + encodeURIComponent('/app/users?x=1'));
    expect(buildLoginUrl('//evil.com')).toBe('/account/login');
    expect(buildLoginUrl('/account/login')).toBe('/account/login');
  });

  it('safeReturnUrl bloquea open-redirect', () => {
    expect(safeReturnUrl('/app/home')).toBe('/app/home');
    for (const bad of ['//evil.com', '/\\evil.com', 'https://evil.com', 'javascript:alert(1)', '', null, undefined, 'app/home', '/users', '/account/login', '/application']) {
      expect(safeReturnUrl(bad as string)).toBeNull();
    }
  });

  it('readReturnUrl lee el parámetro de la query', () => {
    expect(readReturnUrl('?returnUrl=%2Fapp%2Fusers')).toBe('/app/users');
    expect(readReturnUrl('?returnUrl=%2F%2Fevil.com')).toBeNull();
    expect(readReturnUrl('')).toBeNull();
  });
});
