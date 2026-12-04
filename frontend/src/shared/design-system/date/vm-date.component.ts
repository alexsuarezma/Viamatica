import { ChangeDetectionStrategy, Component, forwardRef, input } from '@angular/core';
import { NG_VALUE_ACCESSOR } from '@angular/forms';
import { VmValueAccessor } from '../core/vm-value-accessor';

/** Selector de fecha nativo. El valor es un string `yyyy-MM-dd` (sin zona horaria). */
@Component({
  selector: 'vm-date',
  standalone: true,
  templateUrl: './vm-date.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => VmDateComponent), multi: true }]
})
export class VmDateComponent extends VmValueAccessor<string> {
  /** Fecha mínima `yyyy-MM-dd`. */
  readonly min = input<string>('');
  /** Fecha máxima `yyyy-MM-dd`. */
  readonly max = input<string>('');
  readonly inputId = input<string>('');

  onInput(event: Event): void {
    this.emit((event.target as HTMLInputElement).value || null);
  }

  onBlur(): void {
    this.touch();
  }
}
