import { Injectable, inject } from '@angular/core';
import Swal from 'sweetalert2';
import { VmLocalizer } from '../core/vm-localizer';

export interface VmConfirmOptions {
  /** Texto del botón de confirmar (por defecto "Sí"). */
  confirmText?: string;
  /** Texto del botón de cancelar (por defecto "Cancelar"). */
  cancelText?: string;
  /** `warning` (por defecto), `question`, `info`, `error` o `success`. */
  icon?: 'warning' | 'question' | 'info' | 'error' | 'success';
  /** Botón de confirmar en rojo (acciones destructivas). */
  danger?: boolean;
}

/** Confirmaciones con sweetalert2. La promesa resuelve `true` sólo si el usuario confirma. */
@Injectable({ providedIn: 'root' })
export class VmConfirmService {
  private readonly i18n = inject(VmLocalizer);

  async confirm(message: string, title?: string, options: VmConfirmOptions = {}): Promise<boolean> {
    const result = await Swal.fire({
      title: title ?? this.i18n.l('Confirm'),
      text: message,
      icon: options.icon ?? 'warning',
      showCancelButton: true,
      buttonsStyling: false,
      confirmButtonText: options.confirmText ?? this.i18n.l('Yes'),
      cancelButtonText: options.cancelText ?? this.i18n.l('Cancel'),
      customClass: {
        confirmButton: options.danger ? 'btn btn-danger' : 'btn btn-primary',
        cancelButton: 'btn btn-light ms-3'
      }
    });
    return result.isConfirmed;
  }
}
