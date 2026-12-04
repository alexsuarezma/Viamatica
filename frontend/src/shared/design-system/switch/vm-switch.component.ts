import { ChangeDetectionStrategy, Component, forwardRef, input } from '@angular/core';
import { NG_VALUE_ACCESSOR } from '@angular/forms';
import { VmValueAccessor } from '../core/vm-value-accessor';

/** Interruptor booleano. */
@Component({
  selector: 'vm-switch',
  standalone: true,
  templateUrl: './vm-switch.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => VmSwitchComponent), multi: true }]
})
export class VmSwitchComponent extends VmValueAccessor<boolean> {
  /** Texto a la derecha del interruptor (ya localizado). */
  readonly label = input<string>('');
  readonly inputId = input<string>('');

  onToggle(event: Event): void {
    this.emit((event.target as HTMLInputElement).checked);
    this.touch();
  }
}
