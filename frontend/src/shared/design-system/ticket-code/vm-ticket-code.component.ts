import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Código de turno (p. ej. `INS0007`) en monoespaciada, con chip de punto y hora opcionales. */
@Component({
  selector: 'vm-ticket-code',
  standalone: true,
  templateUrl: './vm-ticket-code.component.html',
  styleUrl: './vm-ticket-code.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmTicketCodeComponent {
  readonly code = input<string | null | undefined>('');
  /** `lg` (72 px, resultado de emisión) o `md` (cabecera del turno). */
  readonly size = input<'lg' | 'md'>('lg');
  /** Nombre del punto (chip). */
  readonly desk = input<string | null | undefined>('');
  /** Texto de la hora ya formateado (p. ej. "emitido a las 10:32"). */
  readonly time = input<string | null | undefined>('');
  /** Anuncia el código a lectores de pantalla (`role="status"`) cuando cambia. */
  readonly announce = input(false);
}
