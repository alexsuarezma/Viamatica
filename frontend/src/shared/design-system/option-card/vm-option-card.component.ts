import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/**
 * Tarjeta seleccionable (radio-card). Se agrupan dentro de un `fieldset` con su `legend`; el grupo comparte `name`
 * y la pantalla guarda el valor elegido (`[checked]` + `(selected)`). Contenido proyectado: chips o detalle extra.
 */
@Component({
  selector: 'vm-option-card',
  standalone: true,
  templateUrl: './vm-option-card.component.html',
  styleUrl: './vm-option-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmOptionCardComponent<T = unknown> {
  /** Nombre del grupo de radios. */
  readonly name = input.required<string>();
  readonly value = input.required<T>();
  readonly checked = input(false);
  readonly disabled = input(false);
  /** Título ya localizado. */
  readonly title = input<string>('');
  /** Texto secundario ya localizado. */
  readonly description = input<string>('');
  /** Clase Keenicons opcional (p. ej. `ki-badge`). */
  readonly icon = input<string>('');
  /** Texto destacado a la derecha (p. ej. precio). */
  readonly meta = input<string>('');

  readonly selected = output<T>();

  select(): void {
    if (!this.disabled()) {
      this.selected.emit(this.value());
    }
  }
}
