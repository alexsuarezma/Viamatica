import { Component, ChangeDetectionStrategy, inject } from '@angular/core';
import { LayoutStoreService } from '@shared/layout/layout-store.service';

@Component({
  selector: 'app-header',
  templateUrl: './header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class HeaderComponent {
  readonly pageTitle = inject(LayoutStoreService).pageTitle;

  /** Fecha larga en es-EC, p. ej. "Jueves, 4 de diciembre de 2026". */
  readonly today = capitalize(
    new Date().toLocaleDateString('es-EC', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
  );
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}
