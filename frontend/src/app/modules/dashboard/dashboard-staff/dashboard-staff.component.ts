import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, Injector, computed, input } from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn } from '@shared/design-system';
import { StaffIndicatorsDto } from '@shared/service-proxies/service-proxies';
import { AdvisorIndicatorRow, SupervisorIndicatorRow, formatMinutes } from '../models/dashboard.models';

/** Sección Personal (REQ-UI10): asesores y supervisores en el rango. */
@Component({
  selector: 'app-dashboard-staff',
  standalone: true,
  imports: [NgTemplateOutlet, ...VM_DESIGN_SYSTEM],
  templateUrl: './dashboard-staff.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DashboardStaffComponent extends AppComponentBase {
  readonly staff = input<StaffIndicatorsDto | null>(null);
  readonly loading = input(false);
  /** Código de estado de usuario → descripción; si falta se muestra el código. */
  readonly statusNames = input<Record<string, string>>({});

  readonly advisorRows = computed<AdvisorIndicatorRow[]>(() => {
    const names = this.statusNames();
    return (this.staff()?.advisors ?? []).map((a) => ({
      userId: a.userId,
      fullName: a.fullName ?? '',
      userName: a.userName ?? '',
      statusId: a.statusId ?? '',
      statusLabel: names[a.statusId ?? ''] ?? a.statusId ?? '',
      deskName: a.deskName ?? '—',
      hasActiveSession: a.hasActiveSession,
      attentionsCompleted: a.attentionsCompleted,
      attentionsAnnulled: a.attentionsAnnulled,
      avgAttention: formatMinutes(a.avgAttentionMinutes)
    }));
  });

  readonly supervisorRows = computed<SupervisorIndicatorRow[]>(() => {
    const names = this.statusNames();
    return (this.staff()?.supervisors ?? []).map((s) => ({
      userId: s.userId,
      fullName: s.fullName ?? '',
      userName: s.userName ?? '',
      statusId: s.statusId ?? '',
      statusLabel: names[s.statusId ?? ''] ?? s.statusId ?? '',
      hasActiveSession: s.hasActiveSession,
      ticketsIssued: s.ticketsIssued,
      usersCreated: s.usersCreated,
      usersPending: s.usersPending
    }));
  });

  readonly advisorColumns: VmColumn[] = [
    { field: 'fullName', header: 'FullName' },
    { field: 'statusId', header: 'Status' },
    { field: 'deskName', header: 'Dashboard.Desk' },
    { field: 'hasActiveSession', header: 'Dashboard.Session', align: 'center' },
    { field: 'attentionsCompleted', header: 'Dashboard.Completed', align: 'end' },
    { field: 'attentionsAnnulled', header: 'Dashboard.Annuls', align: 'end' },
    { field: 'avgAttention', header: 'Dashboard.AvgAttention', align: 'end' }
  ];

  readonly supervisorColumns: VmColumn[] = [
    { field: 'fullName', header: 'FullName' },
    { field: 'statusId', header: 'Status' },
    { field: 'hasActiveSession', header: 'Dashboard.Session', align: 'center' },
    { field: 'ticketsIssued', header: 'Dashboard.Issued', align: 'end' },
    { field: 'usersCreated', header: 'Dashboard.UsersCreated', align: 'end' },
    { field: 'usersPending', header: 'Dashboard.Pending', align: 'end' }
  ];

  constructor(injector: Injector) {
    super(injector);
  }
}
