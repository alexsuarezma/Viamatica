import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AppSessionService } from '@shared/session/app-session.service';

/** Pantallas sólo para anónimos (recuperar contraseña): con sesión iniciada se va a la bienvenida. */
export const anonymousOnlyGuard: CanActivateFn = () =>
  inject(AppSessionService).user ? inject(Router).createUrlTree(['/app/welcome']) : true;
