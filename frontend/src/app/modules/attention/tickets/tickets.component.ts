import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn, VmOption, VmReasonDialogService, vmFormatInstant } from '@shared/design-system';
import {
  AnnulTicketInput,
  AttentionTypeServiceProxy,
  FrontDeskServiceProxy,
  IssueTicketInput,
  StringLookupDto,
  TicketDto,
  TicketServiceProxy
} from '@shared/service-proxies/service-proxies';
import {
  ATTENTION_TYPE_ICONS,
  TICKET_BOARD_REFRESH_MS,
  TICKET_STATUSES,
  TICKET_STATUS_ORDER,
  TicketBoardStatus,
  TicketStatusInfo
} from './models/ticket-models';
import { ReassignTicketDialogComponent } from './reassign-ticket-dialog/reassign-ticket-dialog.component';

/** Turnos del Supervisor (F4-06, handoff `attention-tickets.md`): emitir y tablero del día con refresco periódico. */
@Component({
  selector: 'app-tickets',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './tickets.component.html',
  styleUrl: './tickets.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TicketsComponent extends AppComponentBase implements OnInit, OnDestroy {
  private readonly ticketsProxy = inject(TicketServiceProxy);
  private readonly desksProxy = inject(FrontDeskServiceProxy);
  private readonly typesProxy = inject(AttentionTypeServiceProxy);
  private readonly modal = inject(BsModalService);
  private readonly reasonDialog = inject(VmReasonDialogService);
  private readonly destroyRef = inject(DestroyRef);

  readonly statuses = TICKET_STATUSES;
  readonly statusOrder = TICKET_STATUS_ORDER;
  readonly typeIcons = ATTENTION_TYPE_ICONS;

  readonly columns: VmColumn[] = [
    { field: 'code', header: 'Tickets.Code' },
    { field: 'attentionTypeDescription', header: 'Tickets.AttentionType' },
    { field: 'deskName', header: 'Tickets.Desk' },
    { field: 'issuedTime', header: 'Service.Issued', width: '90px' },
    { field: 'status', header: 'Members.Status' },
    { field: 'advisorName', header: 'Tickets.AdvisorMember' }
  ];

  // Emisión
  readonly attentionTypes = signal<StringLookupDto[]>([]);
  readonly desks = signal<VmOption<number>[]>([]);
  readonly lookupsLoading = signal(true);
  readonly issueForm = new FormGroup({
    attentionTypeId: new FormControl<string | null>(null, Validators.required),
    deskId: new FormControl<number | null>(null, Validators.required)
  });
  readonly selectedType = signal<string | null>(null);
  readonly issuing = signal(false);
  readonly issued = signal<TicketDto | null>(null);

  // Tablero
  readonly board = signal<TicketDto[]>([]);
  readonly boardLoading = signal(false);
  readonly boardError = signal(false);
  readonly page = signal(1);
  readonly pageSize = 10;
  readonly deskFilter = new FormControl<number | null>(null);
  readonly statusFilter = new FormControl<TicketBoardStatus | null>(null);
  readonly onlyMine = new FormControl(false, { nonNullable: true });
  private readonly statusValue = signal<TicketBoardStatus | null>(null);

  readonly statusOptions: VmOption<TicketBoardStatus>[] = TICKET_STATUS_ORDER.map((s) => ({ value: s, label: this.l(TICKET_STATUSES[s].label) }));

  readonly counters = computed(() => {
    const counts: Record<TicketBoardStatus, number> = { PENDING: 0, IN_PROGRESS: 0, FINISHED: 0, ANNULLED: 0 };
    for (const t of this.board()) {
      counts[t.status as TicketBoardStatus] = (counts[t.status as TicketBoardStatus] ?? 0) + 1;
    }
    return counts;
  });
  readonly filtered = computed(() => {
    const status = this.statusValue();
    return status ? this.board().filter((t) => t.status === status) : this.board();
  });
  readonly pageRows = computed(() => this.filtered().slice((this.page() - 1) * this.pageSize, this.page() * this.pageSize));

  readonly canIssue = this.isGranted('Pages.Attention.Tickets.Create');
  readonly canReassign = this.isGranted('Pages.Attention.Tickets.Edit');
  readonly canAnnul = this.isGranted('Pages.Attention.Tickets.Delete');

  private refreshTimer: ReturnType<typeof setInterval> | null = null;
  private boardInFlight = false;

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.loadLookups();
    this.loadBoard();
    this.deskFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reloadBoard());
    this.onlyMine.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reloadBoard());
    this.statusFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((s) => {
      this.statusValue.set(s);
      this.page.set(1);
    });
    this.refreshTimer = setInterval(() => this.loadBoard(true), TICKET_BOARD_REFRESH_MS);
  }

  ngOnDestroy(): void {
    if (this.refreshTimer) {
      clearInterval(this.refreshTimer);
      this.refreshTimer = null;
    }
  }

  statusInfo(status: string | undefined): TicketStatusInfo {
    return TICKET_STATUSES[status as TicketBoardStatus] ?? TICKET_STATUSES.PENDING;
  }

  time(ticket: TicketDto): string {
    return vmFormatInstant(ticket.issuedTime, 'time');
  }

  selectType(id: string): void {
    this.selectedType.set(id);
    this.issueForm.controls.attentionTypeId.setValue(id);
    this.issueForm.controls.attentionTypeId.markAsTouched();
  }

  issue(): void {
    this.issueForm.markAllAsTouched();
    if (this.issueForm.invalid) {
      return;
    }
    const { attentionTypeId, deskId } = this.issueForm.getRawValue();
    this.issuing.set(true);
    this.ticketsProxy
      .issue(new IssueTicketInput({ attentionTypeId: attentionTypeId!, deskId: deskId! }))
      .pipe(finalize(() => this.issuing.set(false)))
      .subscribe((ticket) => {
        this.issued.set(ticket);
        this.notify.success(this.l('Tickets.IssuedToast', ticket.code));
        this.loadBoard(true);
      });
  }

  issueAnother(): void {
    this.issued.set(null);
    this.selectedType.set(null);
    this.issueForm.reset({ attentionTypeId: null, deskId: this.issueForm.controls.deskId.value });
  }

  reassign(ticket: TicketDto): void {
    const ref = this.modal.show(ReassignTicketDialogComponent, {
      class: 'modal-dialog-centered',
      initialState: { ticket, desks: this.desks() }
    });
    ref.content?.saved.subscribe(() => this.loadBoard(true));
  }

  annul(ticket: TicketDto): void {
    this.reasonDialog
      .open({
        title: this.l('Tickets.Annul'),
        subtitle: `${ticket.code} · ${this.l('Tickets.AnnulHint')}`,
        label: this.l('Tickets.AnnulReason'),
        confirmLabel: this.l('Tickets.Annul'),
        danger: true,
        icon: 'ki-cross-circle'
      })
      .subscribe((reason) => {
        if (!reason) {
          return;
        }
        this.ticketsProxy.annul(new AnnulTicketInput({ ticketId: ticket.id, reason })).subscribe(() => {
          this.notify.success(this.l('Tickets.AnnulledToast', ticket.code));
          this.loadBoard(true);
        });
      });
  }

  changePage(page: number): void {
    this.page.set(page);
  }

  loadBoard(silent = false): void {
    if (this.boardInFlight) {
      return;
    }
    this.boardInFlight = true;
    if (!silent) {
      this.boardLoading.set(true);
      this.boardError.set(false);
    }
    this.ticketsProxy
      .getTodayBoard(this.deskFilter.value ?? undefined, undefined, this.onlyMine.value)
      .pipe(
        finalize(() => {
          this.boardInFlight = false;
          this.boardLoading.set(false);
        })
      )
      .subscribe({
        next: (result) => {
          this.board.set(result.items ?? []);
          this.boardError.set(false);
          const pages = Math.max(1, Math.ceil(this.filtered().length / this.pageSize));
          if (this.page() > pages) {
            this.page.set(pages);
          }
        },
        error: () => {
          if (!silent) {
            this.boardError.set(true);
          }
        }
      });
  }

  private reloadBoard(): void {
    this.page.set(1);
    this.loadBoard();
  }

  private loadLookups(): void {
    this.lookupsLoading.set(true);
    let pending = 2;
    const done = () => {
      if (--pending === 0) {
        this.lookupsLoading.set(false);
      }
    };
    this.typesProxy
      .getLookup()
      .pipe(finalize(done))
      .subscribe((r) => this.attentionTypes.set(r.items ?? []));
    this.desksProxy
      .getLookup(true)
      .pipe(finalize(done))
      .subscribe((r) => this.desks.set((r.items ?? []).map((d) => ({ value: d.id, label: d.displayName ?? '' }))));
  }
}
