import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';

export type VmDeskSessionBadgeState = 'none' | 'active' | 'closed';

/** Estado de la sesión de punto del asesor en el header (handoff shell-menu). */
@Component({
  selector: 'vm-desk-session-badge',
  standalone: true,
  templateUrl: './vm-desk-session-badge.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmDeskSessionBadgeComponent {
  private readonly i18n = inject(VmLocalizer);

  readonly state = input<VmDeskSessionBadgeState>('none');
  readonly deskName = input<string | null | undefined>(null);

  readonly tone = computed(() => ({ active: 'success', closed: 'danger', none: 'secondary' })[this.state()]);
  readonly text = computed(() => {
    switch (this.state()) {
      case 'active':
        return this.i18n.l('DeskSessionActive', this.deskName() ?? '');
      case 'closed':
        return this.i18n.l('DeskSessionClosedBadge');
      default:
        return this.i18n.l('DeskSessionNone');
    }
  });
}