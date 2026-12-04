import { Injectable, inject, signal } from '@angular/core';
import { DeskSessionDto, DeskSessionServiceProxy } from '@shared/service-proxies/service-proxies';

export type DeskSessionState = 'none' | 'active' | 'closed';

/**
 * Sesión de punto del asesor (ADR-006). La comparte el badge del header y la pantalla de atención,
 * que es quien abre/cierra y envía el heartbeat cada 60 s.
 */
@Injectable({ providedIn: 'root' })
export class DeskSessionStore {
  private readonly _proxy = inject(DeskSessionServiceProxy);

  readonly session = signal<DeskSessionDto | null>(null);
  readonly state = signal<DeskSessionState>('none');

  refresh(): void {
    this._proxy.getMyCurrent().subscribe({
      // NSwag convierte un resultado null en un DTO vacío: sin id no hay sesión.
      next: (session) => this.set(session?.id ? session : null),
      error: () => this.set(null)
    });
  }

  set(session: DeskSessionDto | null): void {
    this.session.set(session);
    this.state.set(session && !session.endTime ? 'active' : 'none');
  }

  /** La API respondió que la sesión se cerró (abandono o cierre forzado). */
  markClosed(): void {
    this.session.set(null);
    this.state.set('closed');
  }
}
