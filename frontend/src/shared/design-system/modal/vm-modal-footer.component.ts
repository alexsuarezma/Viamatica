import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';

/** Pie de modal (cancelar + guardar). Sustituye a `abp-modal-footer` conservando sus inputs/outputs. */
@Component({
  selector: 'vm-modal-footer',
  standalone: true,
  templateUrl: './vm-modal-footer.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmModalFooterComponent {
  private readonly i18n = inject(VmLocalizer);

  cancelLabel = input(this.i18n.l('Cancel'));
  cancelDisabled = input<boolean>();
  saveLabel = input(this.i18n.l('Save'));
  saveDisabled = input<boolean>();
  /** Muestra la nota "* Campos obligatorios" a la izquierda. */
  showRequiredNote = input<boolean>(false);
  /** Guardando: deshabilita ambos botones y muestra un spinner en "guardar". */
  saving = input<boolean>(false);

  readonly requiredNote = this.i18n.l('RequiredFields');

  // eslint-disable-next-line @angular-eslint/no-output-on-prefix
  onCancelClick = output<MouseEvent>();
}
