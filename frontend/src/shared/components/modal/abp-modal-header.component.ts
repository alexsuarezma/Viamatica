import {
  Component,
  input,
  output,
  EventEmitter,
  ChangeDetectionStrategy,
  Injector
} from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';

@Component({
  selector: 'abp-modal-header',
  templateUrl: './abp-modal-header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AbpModalHeaderComponent extends AppComponentBase {
  title = input<string>();
  /** Texto secundario bajo el título. */
  subtitle = input<string>();
  /** Clase Keenicons del ícono (p. ej. 'ki-user'). */
  icon = input<string>();
  /** Color del tema para el ícono: primary, success, warning... */
  iconColor = input<string>('primary');
  /** Iniciales a mostrar en lugar del ícono (p. ej. al editar un usuario). */
  avatarText = input<string>();

  onCloseClick = output<EventEmitter<number>>();

  constructor(injector: Injector) {
    super(injector);
  }
}
