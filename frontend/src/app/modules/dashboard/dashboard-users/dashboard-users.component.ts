import { ChangeDetectionStrategy, Component, Injector, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn } from '@shared/design-system';
import { UserIndicatorsDto } from '@shared/service-proxies/service-proxies';

/** Sección Usuarios (REQ-UI08): 8 KPI y tabla por rol. No depende del rango de fechas. */
@Component({
  selector: 'app-dashboard-users',
  standalone: true,
  imports: [RouterLink, ...VM_DESIGN_SYSTEM],
  templateUrl: './dashboard-users.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DashboardUsersComponent extends AppComponentBase {
  readonly indicators = input<UserIndicatorsDto | null>(null);
  readonly loading = input(false);

  readonly roleRows = computed(() => this.indicators()?.byRole ?? []);

  /** BLO + bloqueo temporal de ABP (`lockedOut`); el desglose va en el detalle. */
  readonly blockedTotal = computed(() => {
    const i = this.indicators();
    return i ? i.blocked + i.lockedOut : null;
  });

  readonly blockedDetail = computed(() => {
    const i = this.indicators();
    return i ? this.l('Dashboard.BlockedDetail', i.blocked, i.lockedOut) : '';
  });

  readonly roleColumns: VmColumn[] = [
    { field: 'roleName', header: 'Role' },
    { field: 'total', header: 'Dashboard.Total', align: 'end' },
    { field: 'active', header: 'Dashboard.Active', align: 'end' },
    { field: 'inactive', header: 'Dashboard.Inactive', align: 'end' },
    { field: 'pending', header: 'Dashboard.Pending', align: 'end' },
    { field: 'rejected', header: 'Dashboard.Rejected', align: 'end' },
    { field: 'blocked', header: 'Dashboard.Blocked', align: 'end' },
    { field: 'lockedOut', header: 'Dashboard.LockedOut', align: 'end' },
    { field: 'withActiveSession', header: 'Dashboard.WithSession', align: 'end' }
  ];

  constructor(injector: Injector) {
    super(injector);
  }
}
