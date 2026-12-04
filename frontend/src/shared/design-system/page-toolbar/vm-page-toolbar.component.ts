import { ChangeDetectionStrategy, Component, inject, input, model, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { VmLocalizer } from '../core/vm-localizer';

/**
 * Barra superior de una pantalla de listado: buscador + filtros + acciones.
 * Ranuras: `<ng-container filters>` y `<ng-container actions>` (cualquier elemento con el atributo).
 */
@Component({
  selector: 'vm-page-toolbar',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './vm-page-toolbar.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmPageToolbarComponent {
  private readonly i18n = inject(VmLocalizer);

  /** Texto de búsqueda (two-way: `[(search)]`). */
  readonly search = model('');
  readonly placeholder = input(this.i18n.l('SearchWithThreeDot'));
  /** Oculta el buscador (pantallas sólo con acciones). */
  readonly showSearch = input(true);
  /** Se emite al presionar Enter en el buscador. */
  readonly searchSubmit = output<string>();
}
