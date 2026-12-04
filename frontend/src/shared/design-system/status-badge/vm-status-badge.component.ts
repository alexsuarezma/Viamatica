import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type VmTone = 'primary' | 'success' | 'warning' | 'danger' | 'info' | 'secondary';

/** Tono por código de estado de usuario, atención y membresía. */
export const VM_STATUS_TONES: Record<string, VmTone> = {
  // UserStatus
  ACT: 'success',
  PEN: 'warning',
  REC: 'danger',
  INA: 'secondary',
  BLO: 'danger',
  // AttentionStatus / ticket
  ATE: 'primary',
  FIN: 'success',
  ANU: 'secondary',
  // MembershipStatus
  CPL: 'info',
  REE: 'secondary',
  CAN: 'danger',
  VEN: 'warning'
};

/** Badge de estado con color según el código (`ACT`, `PEN`, `INA`, `BLO`, `REC`, `FIN`, `ANU`…). */
@Component({
  selector: 'vm-status-badge',
  standalone: true,
  templateUrl: './vm-status-badge.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmStatusBadgeComponent {
  readonly status = input<string | null | undefined>('');
  /** Texto a mostrar (ya localizado). Si falta se muestra el código. */
  readonly label = input<string>('');
  /** Fuerza un tono distinto al del código. */
  readonly tone = input<VmTone | null>(null);

  readonly resolvedTone = computed<VmTone>(
    () => this.tone() ?? VM_STATUS_TONES[(this.status() ?? '').toUpperCase()] ?? 'secondary'
  );
  readonly text = computed(() => this.label() || this.status() || '');
}
