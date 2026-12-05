import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { VmTone } from '../status-badge/vm-status-badge.component';

/** KPI: valor grande con etiqueta, ícono y variación opcional. */
@Component({
  selector: 'vm-stat-card',
  standalone: true,
  templateUrl: './vm-stat-card.component.html',
  styleUrl: './vm-stat-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmStatCardComponent {
  /** Etiqueta ya localizada. */
  readonly label = input<string>('');
  readonly value = input<string | number | null | undefined>(null);
  /** Clase Keenicons (p. ej. `ki-profile-user`). */
  readonly icon = input<string>('');
  readonly tone = input<VmTone>('primary');
  /** Variación porcentual (positiva sube, negativa baja). */
  readonly delta = input<number | null>(null);
  /** Texto secundario bajo la etiqueta (ya localizado), p. ej. un desglose. */
  readonly detail = input<string>('');
  readonly loading = input(false);

  readonly deltaPositive = computed(() => (this.delta() ?? 0) >= 0);
  readonly displayValue = computed(() => (this.value() === null || this.value() === undefined ? '—' : this.value()));
}
