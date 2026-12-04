import { ChangeDetectionStrategy, Component, forwardRef, input } from '@angular/core';
import { NG_VALUE_ACCESSOR } from '@angular/forms';
import { VmValueAccessor } from '../core/vm-value-accessor';

/** Campo de texto (`text`, `email`, `password`, `number`, `tel`) como ControlValueAccessor. */
@Component({
  selector: 'vm-input',
  standalone: true,
  templateUrl: './vm-input.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => VmInputComponent), multi: true }]
})
export class VmInputComponent extends VmValueAccessor<string | number> {
  readonly type = input<'text' | 'email' | 'password' | 'number' | 'tel'>('text');
  /** Clase Keenicons opcional (p. ej. `ki-magnifier`). */
  readonly icon = input<string>('');
  readonly placeholder = input<string>('');
  readonly maxlength = input<number | null>(null);
  readonly readonly = input(false);
  readonly autocomplete = input<string>('off');
  /** `id` del `<input>` interno (enlazar con `vm-form-field [forId]`). */
  readonly inputId = input<string>('');

  /** En `type="number"` emite `number` (o `null` si está vacío); en el resto, `string`. */
  onInput(event: Event): void {
    const raw = (event.target as HTMLInputElement).value;
    if (this.type() === 'number') {
      const parsed = raw === '' ? null : Number(raw);
      this.emit(parsed === null || Number.isNaN(parsed) ? null : parsed);
      return;
    }
    this.emit(raw);
  }

  onBlur(): void {
    this.touch();
  }
}
