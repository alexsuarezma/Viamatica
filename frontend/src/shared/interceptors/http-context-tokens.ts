import { HttpContextToken } from '@angular/common/http';

/**
 * Marca una request para que NO cuente en el indicador global de carga (`LoadingService`).
 * Uso: `http.get(url, { context: new HttpContext().set(SKIP_LOADING, true) })`.
 * Pensado para heartbeats, polling y SignalR.
 */
export const SKIP_LOADING = new HttpContextToken<boolean>(() => false);
