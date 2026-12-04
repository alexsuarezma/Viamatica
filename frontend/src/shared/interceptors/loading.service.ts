import { Injectable, computed, signal } from '@angular/core';

/** Contador de requests HTTP en vuelo. Alimenta `vm-loading-bar`. */
@Injectable({ providedIn: 'root' })
export class LoadingService {
  private readonly _pending = signal(0);

  /** Número de requests en vuelo. */
  readonly pending = this._pending.asReadonly();
  /** `true` mientras haya al menos una request en vuelo. */
  readonly isLoading = computed(() => this._pending() > 0);

  start(): void {
    this._pending.update((n) => n + 1);
  }

  stop(): void {
    this._pending.update((n) => Math.max(0, n - 1));
  }
}
