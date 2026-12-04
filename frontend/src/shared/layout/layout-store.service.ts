import { Injectable, signal } from '@angular/core';

/**
 * Estado compartido del layout del backoffice.
 */
@Injectable()
export class LayoutStoreService {
  /** Título que muestra el header; lo publica el menú lateral según el ítem activo. */
  readonly pageTitle = signal('');

  setPageTitle(title: string): void {
    this.pageTitle.set(title);
  }
}
