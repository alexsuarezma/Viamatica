import { AppConsts } from '@shared/AppConsts';

export const LOGIN_PATH = '/account/login';

function hasControlChars(value: string): boolean {
    return Array.from(value).some((c) => c.charCodeAt(0) < 0x20);
}

/**
 * Acepta sólo rutas internas del backoffice (`/app/...`): evita open-redirect con `//host`, `/\host`, `http://…` o
 * `javascript:`, y no vuelve a `/account` ni a rutas que no existen (p. ej. `/users`).
 */
export function safeReturnUrl(value: string | null | undefined): string | null {
    if (!value || typeof value !== 'string') {
        return null;
    }
    if (!value.startsWith('/') || value.startsWith('//') || value.includes('\\') || hasControlChars(value)) {
        return null;
    }
    // Sólo rutas del backoffice: nunca el login ni rutas sueltas que no existen en la raíz
    if (!/^\/app(\/|\?|#|$)/.test(value)) {
        return null;
    }
    return value;
}

/** URL del login con `returnUrl` (omitido si la ruta actual no es segura o ya es de `/account`). */
export function buildLoginUrl(currentPath: string): string {
    const safe = safeReturnUrl(currentPath);
    return safe ? `${LOGIN_PATH}?returnUrl=${encodeURIComponent(safe)}` : LOGIN_PATH;
}

/** `returnUrl` de la URL actual si es válido. */
export function readReturnUrl(search: string = location.search): string | null {
    return safeReturnUrl(new URLSearchParams(search).get('returnUrl'));
}

/** Descarta el token y la cookie cifrada de la sesión. */
export function clearAuthSession(): void {
    abp.auth.clearToken();
    abp.utils.deleteCookie(AppConsts.authorization.encryptedAuthTokenName);
}

/** Costura de navegación (recarga completa) para poder sustituirla en pruebas. */
export const browserNavigation = {
    assign: (url: string): void => {
        location.href = url;
    }
};

/** Limpia la sesión y navega (recarga completa) al login conservando la ruta actual como `returnUrl`. */
export function redirectToLogin(): void {
    clearAuthSession();
    if (location.pathname.startsWith('/account')) {
        return; // ya estamos en el login: no recargar en bucle
    }
    const base = (AppConsts.appBaseHref ?? '/').replace(/\/$/, '');
    browserNavigation.assign(base + buildLoginUrl(location.pathname + location.search + location.hash));
}
