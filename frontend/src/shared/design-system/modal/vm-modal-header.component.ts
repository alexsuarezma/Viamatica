import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';

/** Cabecera de modal. Sustituye a `abp-modal-header` conservando sus inputs/outputs. */
@Component({
  selector: 'vm-modal-header',
  standalone: true,
  templateUrl: './vm-modal-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmModalHeaderComponent {
  readonly i18n = inject(VmLocalizer);

  title = input<string>();
  /** Texto secundario bajo el título. */
  subtitle = input<string>();
  /** Clase Keenicons del ícono (p. ej. 'ki-user'). */
  icon = input<string>();
  /** Color del tema para el ícono: primary, success, warning... */
  iconColor = input<string>('primary');
  /** Iniciales a mostrar en lugar del ícono (p. ej. al editar un usuario). */
  avatarText = input<string>();

  // eslint-disable-next-line @angular-eslint/no-output-on-prefix
  onCloseClick = output<MouseEvent>();
}
