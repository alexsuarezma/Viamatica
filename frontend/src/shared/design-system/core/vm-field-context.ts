import { InjectionToken, Signal } from '@angular/core';

/**
 * Contexto que `vm-form-field` ofrece a los controles proyectados (`vm-input`, `vm-select`, `vm-date`)
 * para enlazar `aria-invalid` y `aria-describedby` con el mensaje de error.
 */
export interface VmFieldContext {
  /** `true` mientras se muestra un error. */
  readonly hasError: Signal<boolean>;
  /** `id` del elemento que contiene el mensaje de error. */
  readonly errorId: Signal<string>;
}

export const VM_FIELD_CONTEXT = new InjectionToken<VmFieldContext>('VM_FIELD_CONTEXT');
