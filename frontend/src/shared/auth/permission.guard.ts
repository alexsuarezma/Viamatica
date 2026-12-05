import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Route, Router, UrlSegment, UrlTree } from '@angular/router';
import { PermissionCheckerService } from 'abp-ng2-module';
import { AppSessionService } from '@shared/session/app-session.service';
import { safeReturnUrl } from './return-url';

/**
 * Guard de las rutas del backoffice (canMatch + canActivate). Sin sesión → login con returnUrl;
 * sin el permiso de `data.permission` → bienvenida.
 */
function check(permission: string | undefined, url: string): boolean | UrlTree {
  const router = inject(Router);
  if (!inject(AppSessionService).user) {
    const returnUrl = safeReturnUrl(url);
    return router.createUrlTree(['/account/login'], returnUrl ? { queryParams: { returnUrl } } : {});
  }

  if (!permission || inject(PermissionCheckerService).isGranted(permission)) {
    return true;
  }

  return router.createUrlTree(['/app/welcome']);
}

export const permissionGuard: CanMatchFn & CanActivateFn = (
  route: Route | import('@angular/router').ActivatedRouteSnapshot,
  stateOrSegments: UrlSegment[] | import('@angular/router').RouterStateSnapshot
) => {
  // En canMatch los segmentos son relativos a la ruta padre (`users` dentro de `/app/security`): la URL completa
  // sale de la navegación en curso; si no, el returnUrl del login quedaba en `/users` y no existe en la raíz.
  const url = Array.isArray(stateOrSegments)
    ? (inject(Router).getCurrentNavigation()?.extractedUrl.toString() ?? '/' + stateOrSegments.map((s) => s.path).join('/'))
    : stateOrSegments.url;
  return check(route.data?.['permission'], url);
};
