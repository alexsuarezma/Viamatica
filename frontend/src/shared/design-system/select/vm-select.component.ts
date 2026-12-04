import { ChangeDetectionStrategy, Component, forwardRef, input } from '@angular/core';
import { NG_VALUE_ACCESSOR } from '@angular/forms';
import { VmValueAccessor } from '../core/vm-value-accessor';

export interface VmOption<T = unknown> {
  value: T;
  /** Texto ya localizado. */
  label: string;
  disabled?: boolean;
}

/**
 * Lista desplegable nativa. Soporta valores de cualquier tipo (número, string, objeto).
 * Siempre incluye una primera opción vacía (texto = `placeholder`, valor `null`), de modo que
 * `null` es un estado seleccionable y consistente con el modelo del formulario.
 */
@Component({
  selector: 'vm-select',
  standalone: true,
  templateUrl: './vm-select.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => VmSelectComponent), multi: true }]
})
export class VmSelectComponent extends VmValueAccessor<unknown> {
  readonly options = input<VmOption[]>([]);
  /** Texto de la opción vacía (valor `null`). */
  readonly placeholder = input<string>('');
  readonly inputId = input<string>('');
  /** Comparador de valores (por defecto `===`); útil cuando el valor es un objeto recargado del servidor. */
  readonly compareWith = input<(a: unknown, b: unknown) => boolean>((a, b) => a === b);

  isSelected(option: VmOption): boolean {
    const current = this.value();
    return current !== null && current !== undefined && this.compareWith()(option.value, current);
  }

  onSelect(event: Event): void {
    const index = (event.target as HTMLSelectElement).selectedIndex - 1; // 0 = opción vacía
    this.emit(index >= 0 ? this.options()[index].value : null);
  }

  onBlur(): void {
    this.touch();
  }
}
