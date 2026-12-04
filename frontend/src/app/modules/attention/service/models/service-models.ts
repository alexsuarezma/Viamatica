/** Pasos del flujo de atención (índice del `vm-stepper`). */
export const SERVICE_STEPS = ['Service.StepSession', 'Service.StepQueue', 'Service.StepMember', 'Service.StepProcess', 'Service.StepClose'] as const;

export enum ServiceStep {
  Session = 0,
  Queue = 1,
  Member = 2,
  Process = 3,
  Close = 4
}

/** Heartbeat de la sesión de punto (ADR-006: se cierra como abandonada tras 15 min sin heartbeat). */
export const DESK_HEARTBEAT_MS = 60000;
/** Refresco de la cola mientras la pantalla está abierta (no hay SignalR en v1). */
export const QUEUE_REFRESH_MS = 20000;

/** Códigos de `AttentionStatus` (catálogo con Id fijo). */
export const ATTENTION_STATUS = { pending: 'PEN', inProgress: 'ATE', finished: 'FIN', annulled: 'ANU' } as const;

/**
 * Mensaje (`error.message`, ya localizado) de un error de la API de ABP, sea un `ApiException` de NSwag
 * (`response` en texto) o un `HttpErrorResponse` con cuerpo Blob. `null` si no se puede leer.
 */
export async function readApiErrorMessage(error: unknown): Promise<string | null> {
  try {
    const e = error as { response?: unknown; error?: unknown };
    let text: string | null = null;
    if (typeof e?.response === 'string') {
      text = e.response;
    } else if (e?.error instanceof Blob) {
      text = await e.error.text();
    } else if (typeof e?.error === 'string') {
      text = e.error;
    } else if (e?.error && typeof e.error === 'object') {
      return ((e.error as { error?: { message?: string } }).error?.message ?? null) || null;
    }
    if (!text) {
      return null;
    }
    const body = JSON.parse(text) as { error?: { message?: string } };
    return body?.error?.message ?? null;
  } catch {
    return null;
  }
}

/**
 * Los proxies NSwag convierten un resultado `null` en un DTO vacío (`fromJS(null)`): se considera nulo si no tiene `id`.
 */
export function orNull<T extends { id?: number | undefined }>(dto: T | null | undefined): T | null {
  return dto && dto.id ? dto : null;
}
