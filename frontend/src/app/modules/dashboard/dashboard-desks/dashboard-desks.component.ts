import { ChangeDetectionStrategy, Component, Injector, computed, input } from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn } from '@shared/design-system';
import { VM_CHART_COLORS, VmChartComponent, VmChartSeries } from '@shared/design-system/chart';
import { DeskIndicatorDto } from '@shared/service-proxies/service-proxies';
import { AttentionTypeTotalRow, DeskIndicatorRow, formatMinutes } from '../models/dashboard.models';

/** Sección Puntos (REQ-UI09): emitidos vs atendidos por punto, emitidos por tipo de atención y detalle. */
@Component({
  selector: 'app-dashboard-desks',
  standalone: true,
  imports: [VmChartComponent, ...VM_DESIGN_SYSTEM],
  templateUrl: './dashboard-desks.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DashboardDesksComponent extends AppComponentBase {
  readonly desks = input<DeskIndicatorDto[]>([]);
  readonly loading = input(false);
  /** Id del tipo de atención → nombre; si falta se muestra el código. */
  readonly attentionTypeNames = input<Record<string, string>>({});

  readonly issuedVsAttendedColors = [VM_CHART_COLORS.primarySoft, VM_CHART_COLORS.primary];
  readonly byTypeColors = [VM_CHART_COLORS.primary];

  readonly rows = computed<DeskIndicatorRow[]>(() =>
    this.desks().map((d) => ({
      deskId: d.deskId,
      deskName: d.deskName ?? '',
      isActive: d.isActive,
      assignedAdvisors: d.assignedAdvisors,
      ticketsIssued: d.ticketsIssued,
      ticketsAttended: d.ticketsAttended,
      ticketsInProgress: d.ticketsInProgress,
      ticketsAnnulled: d.ticketsAnnulled,
      ticketsPending: d.ticketsPending,
      avgWait: formatMinutes(d.avgWaitMinutes),
      avgAttention: formatMinutes(d.avgAttentionMinutes)
    }))
  );

  readonly totalIssued = computed(() => this.desks().reduce((sum, d) => sum + d.ticketsIssued, 0));
  readonly hasTickets = computed(() => this.totalIssued() > 0);

  readonly deskCategories = computed(() => this.rows().map((r) => r.deskName));
  readonly deskSeries = computed<VmChartSeries[]>(() => [
    { name: this.l('Dashboard.Issued'), data: this.rows().map((r) => r.ticketsIssued) },
    { name: this.l('Dashboard.Attended'), data: this.rows().map((r) => r.ticketsAttended) }
  ]);
  readonly deskChartLabel = computed(() =>
    `${this.l('Dashboard.TicketsByDesk')}: ` +
    this.rows()
      .map((r) => `${r.deskName} ${r.ticketsIssued} ${this.l('Dashboard.Issued')}, ${r.ticketsAttended} ${this.l('Dashboard.Attended')}`)
      .join('; ')
  );

  /** Emitidos por tipo de atención, sumando todos los puntos. */
  readonly typeRows = computed<AttentionTypeTotalRow[]>(() => {
    const names = this.attentionTypeNames();
    const totals = new Map<string, number>();
    for (const desk of this.desks()) {
      for (const t of desk.byAttentionType ?? []) {
        const id = t.attentionTypeId ?? '';
        totals.set(id, (totals.get(id) ?? 0) + t.count);
      }
    }
    return [...totals.entries()]
      .map(([id, count]) => ({ id, name: names[id] ?? id, count }))
      .sort((a, b) => b.count - a.count);
  });
  readonly typeCategories = computed(() => this.typeRows().map((r) => r.name));
  readonly typeSeries = computed<VmChartSeries[]>(() => [{ name: this.l('Dashboard.Issued'), data: this.typeRows().map((r) => r.count) }]);
  readonly typeChartLabel = computed(
    () => `${this.l('Dashboard.ByAttentionType')}: ` + this.typeRows().map((r) => `${r.name} ${r.count}`).join('; ')
  );
  readonly typeChartHeight = computed(() => Math.max(200, this.typeRows().length * 48 + 80));

  readonly typeColumns: VmColumn[] = [
    { field: 'name', header: 'Tickets.AttentionType' },
    { field: 'count', header: 'Dashboard.Issued', align: 'end' }
  ];

  readonly deskColumns: VmColumn[] = [
    { field: 'deskName', header: 'Dashboard.Desk' },
    { field: 'assignedAdvisors', header: 'Dashboard.AssignedAdvisors', align: 'end' },
    { field: 'ticketsIssued', header: 'Dashboard.Issued', align: 'end' },
    { field: 'ticketsAttended', header: 'Dashboard.Attended', align: 'end' },
    { field: 'ticketsInProgress', header: 'Dashboard.InProgress', align: 'end' },
    { field: 'ticketsAnnulled', header: 'Dashboard.Annulled', align: 'end' },
    { field: 'ticketsPending', header: 'Dashboard.PendingTickets', align: 'end' },
    { field: 'avgWait', header: 'Dashboard.AvgWait', align: 'end' },
    { field: 'avgAttention', header: 'Dashboard.AvgAttention', align: 'end' }
  ];

  constructor(injector: Injector) {
    super(injector);
  }
}
