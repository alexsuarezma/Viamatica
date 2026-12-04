import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Indicador de pasos horizontal: pasos anteriores al actual con check, el actual resaltado. */
@Component({
  selector: 'vm-stepper',
  standalone: true,
  templateUrl: './vm-stepper.component.html',
  styleUrl: './vm-stepper.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmStepperComponent {
  /** Etiquetas ya localizadas. */
  readonly steps = input<string[]>([]);
  /** Paso actual (base 0). */
  readonly current = input(0);
}
