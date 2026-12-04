import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import moment from 'moment';
import { VmLocalizer } from '../core/vm-localizer';
import { VmStatusBadgeComponent } from '../status-badge/vm-status-badge.component';

/** Asesor asignado a un punto (forma de `DeskAdvisorDto`). */
export interface VmDeskCardAdvisor {
  userId: number;
  userName?: string;
  fullName?: string;
  statusId?: string;
  hasOpenSession: boolean;
}

/** Sesión de punto abierta (forma de `OpenDeskSessionDto`). */
export interface VmDeskCardSession {
  deskSessionId: number;
  userId: number;
  userName?: string;
  startTime: moment.Moment;
  lastHeartbeatTime: moment.Moment;
}

/** Punto del tablero de asignación (forma de `DeskBoardItemDto`). */
export interface VmDeskCardData {
  deskId: number;
  deskName?: string;
  isActive: boolean;
  advisors?: VmDeskCardAdvisor[];
  openSession?: VmDeskCardSession | null;
}

export interface VmDeskCardUnassignEvent {
  desk: VmDeskCardData;
  advisor: VmDeskCardAdvisor;
}

/**
 * Tarjeta de un punto en el tablero de asignación de asesores (handoff `attention-desk-assignments`):
 * cabecera con cupo y estado, franja de sesión abierta (con "Forzar cierre"), ranuras de asesores y botón "Asignar asesor".
 */
@Component({
  selector: 'vm-desk-card',
  standalone: true,
  imports: [VmStatusBadgeComponent],
  templateUrl: './vm-desk-card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmDeskCardComponent {
  readonly i18n = inject(VmLocalizer);

  readonly desk = input.required<VmDeskCardData>();
  /** Cupo máximo de asesores activos por punto. */
  readonly maxAdvisors = input(2);
  readonly canAssign = input(true);
  readonly canUnassign = input(true);
  readonly canForceClose = input(true);
  /** Deshabilita las acciones mientras hay una operación en curso sobre el punto. */
  readonly busy = input(false);

  readonly assign = output<VmDeskCardData>();
  readonly unassign = output<VmDeskCardUnassignEvent>();
  readonly forceClose = output<VmDeskCardData>();

  readonly advisors = computed(() => this.desk().advisors ?? []);
  readonly session = computed(() => this.desk().openSession ?? null);
  /** Ranuras a dibujar: los asesores asignados más las libres hasta completar el cupo. */
  readonly slots = computed<(VmDeskCardAdvisor | null)[]>(() => {
    const list: (VmDeskCardAdvisor | null)[] = [...this.advisors()];
    while (list.length < this.maxAdvisors()) {
      list.push(null);
    }
    return list;
  });
  readonly activeCount = computed(() => this.advisors().filter((a) => !a.statusId || a.statusId === 'ACT').length);
  readonly isFull = computed(() => this.activeCount() >= this.maxAdvisors());
  readonly capacityText = computed(() => this.i18n.l('DeskAssignments.Capacity', this.activeCount(), this.maxAdvisors()));
  readonly statusLabel = computed(() => this.i18n.l(this.desk().isActive ? 'FrontDesks.StatusActive' : 'FrontDesks.StatusInactive'));
  readonly assignLabel = computed(() =>
    this.isFull() ? this.i18n.l('DeskAssignments.FullCapacity', this.activeCount(), this.maxAdvisors()) : this.i18n.l('DeskAssignments.AssignAdvisor')
  );
  readonly assignDisabled = computed(() => this.busy() || this.isFull() || !this.desk().isActive);

  readonly sessionSince = computed(() => {
    const s = this.session();
    if (!s) {
      return '';
    }
    const heartbeat = moment.duration(moment().diff(s.lastHeartbeatTime)).humanize();
    return this.i18n.l('DeskAssignments.SessionSince', s.startTime.format('HH:mm'), heartbeat);
  });

  initials(advisor: VmDeskCardAdvisor): string {
    const source = (advisor.fullName || advisor.userName || '?').trim();
    return source
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0).toUpperCase())
      .join('');
  }
}
