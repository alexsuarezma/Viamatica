import { Injectable } from '@angular/core';

/** Toasts del backoffice: envoltorio de `abp.notify` (toastr). */
@Injectable({ providedIn: 'root' })
export class VmNotifyService {
  success(message: string, title?: string): void {
    abp.notify.success(message, title);
  }

  info(message: string, title?: string): void {
    abp.notify.info(message, title);
  }

  warn(message: string, title?: string): void {
    abp.notify.warn(message, title);
  }

  error(message: string, title?: string): void {
    abp.notify.error(message, title);
  }
}
