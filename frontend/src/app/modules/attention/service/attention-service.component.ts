import { ChangeDetectionStrategy, Component, Injector, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import { Observable } from 'rxjs';
import { finalize, switchMap } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { DeskSessionStore } from '@shared/layout/desk-session-store.service';
import { VM_DESIGN_SYSTEM, VmColumn, VmConfirmService, VmReasonDialogService, VmValidators, vmFormatInstant } from '@shared/design-system';
import {
  AddProcessInput,
  AnnulAttentionInput,
  AssignedDeskDto,
  AttentionDto,
  AttentionServiceProxy,
  AttentionTypeServiceProxy,
  DeskSessionDto,
  DeskSessionServiceProxy,
  IdentifyMemberInput,
  Int32EntityDto,
  MemberDto,
  MemberServiceProxy,
  QueueItemDto,
  StartAttentionInput,
  StringLookupDto,
  TicketDetailDto,
  WelcomeServiceProxy
} from '@shared/service-proxies/service-proxies';
import { MemberFormComponent } from '@app/modules/members/member-form/member-form.component';
import { buildMemberForm, memberFormToDto } from '@app/modules/members/models/member-form';
import { ATTENTION_TYPE_ICONS } from '../tickets/models/ticket-models';
import { AddProcessDialogComponent } from './add-process-dialog/add-process-dialog.component';
import {
  ATTENTION_STATUS,
  DESK_HEARTBEAT_MS,
  QUEUE_REFRESH_MS,
  SERVICE_STEPS,
  ServiceStep,
  orNull,
  readApiErrorMessage
} from './models/service-models';
import { ServiceProcessComponent } from './service-process/service-process.component';

/**
 * Atención al socio del Asesor (F4-07, handoff `attention-service.md`): sesión de punto con heartbeat,
 * cola, socio, proceso y cierre. El paso actual se deriva del estado del servidor.
 */
@Component({
  selector: 'app-attention-service',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM, MemberFormComponent, ServiceProcessComponent],
  templateUrl: './attention-service.component.html',
  styleUrl: './attention-service.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AttentionServiceComponent extends AppComponentBase implements OnInit, OnDestroy {
  private readonly deskProxy = inject(DeskSessionServiceProxy);
  private readonly attentionProxy = inject(AttentionServiceProxy);
  private readonly membersProxy = inject(MemberServiceProxy);
  private readonly typesProxy = inject(AttentionTypeServiceProxy);
  private readonly welcomeProxy = inject(WelcomeServiceProxy);
  private readonly modal = inject(BsModalService);
  private readonly confirm = inject(VmConfirmService);
  private readonly reasonDialog = inject(VmReasonDialogService);
  readonly deskStore = inject(DeskSessionStore);

  readonly stepLabels = SERVICE_STEPS.map((s) => this.l(s));
  readonly Step = ServiceStep;
  readonly typeIcons = ATTENTION_TYPE_ICONS;

  readonly queueColumns: VmColumn[] = [
    { field: 'code', header: 'Service.Ticket' },
    { field: 'attentionTypeDescription', header: 'Service.Process' },
    { field: 'issuedTime', header: 'Service.Issued', width: '110px' },
    { field: 'waitingMinutes', header: 'Service.Waiting', width: '110px' }
  ];

  // Estado
  readonly initializing = signal(true);
  readonly assignedDesk = signal<AssignedDeskDto | null>(null);
  readonly opening = signal(false);
  readonly sessionError = signal<string | null>(null);
  readonly queue = signal<QueueItemDto[]>([]);
  readonly queueLoading = signal(false);
  readonly queueError = signal(false);
  readonly current = signal<TicketDetailDto | null>(null);
  readonly busy = signal(false);
  readonly processResult = signal<string | null>(null);
  readonly attentionTypes = signal<StringLookupDto[]>([]);

  // Socio
  readonly searchForm = new FormGroup({
    identification: new FormControl('', { nonNullable: true, validators: [Validators.required, VmValidators.identification()] })
  });
  readonly searching = signal(false);
  readonly foundMember = signal<MemberDto | null>(null);
  readonly notFoundFor = signal<string | null>(null);
  readonly registering = signal(false);
  readonly memberForm = buildMemberForm();
  readonly canRegisterMember = this.isGranted('Pages.Members.Members.Create');

  readonly sessionActive = computed(() => this.deskStore.state() === 'active');
  readonly sessionClosed = computed(() => this.deskStore.state() === 'closed');
  readonly currentAttention = computed<AttentionDto | null>(
    () => this.current()?.attentions?.find((a) => a.statusCode === ATTENTION_STATUS.inProgress) ?? null
  );
  readonly step = computed<ServiceStep>(() => {
    if (!this.sessionActive()) {
      return ServiceStep.Session;
    }
    const attention = this.currentAttention();
    if (!attention) {
      return ServiceStep.Queue;
    }
    if (!attention.memberId) {
      return ServiceStep.Member;
    }
    return this.processResult() ? ServiceStep.Close : ServiceStep.Process;
  });
  readonly deskName = computed(() => this.deskStore.session()?.deskName ?? this.assignedDesk()?.deskName ?? '');

  private heartbeatTimer: ReturnType<typeof setInterval> | null = null;
  private queueTimer: ReturnType<typeof setInterval> | null = null;
  private queueInFlight = false;

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.welcomeProxy.getSummary().subscribe((s) => this.assignedDesk.set(s.assignedDesk?.deskId ? s.assignedDesk : null));
    this.typesProxy.getLookup().subscribe((r) => this.attentionTypes.set(r.items ?? []));
    this.deskProxy
      .getMyCurrent()
      .pipe(finalize(() => this.initializing.set(false)))
      .subscribe({
        next: (s) => this.applySession(orNull(s)),
        error: () => this.applySession(null)
      });
  }

  ngOnDestroy(): void {
    this.stopTimers();
  }

  // ---- Sesión de punto ----

  openSession(): void {
    this.opening.set(true);
    this.sessionError.set(null);
    this.deskProxy
      .open()
      .pipe(finalize(() => this.opening.set(false)))
      .subscribe({
        next: (s) => this.applySession(orNull(s)),
        error: async (e) => this.sessionError.set(await readApiErrorMessage(e))
      });
  }

  async closeSession(): Promise<void> {
    const ok = await this.confirm.confirm(this.l('Service.CloseSessionConfirm', this.deskName()), this.l('Service.CloseSession'), {
      confirmText: this.l('Service.CloseSession')
    });
    if (!ok) {
      return;
    }
    this.deskProxy.close().subscribe(() => {
      this.stopTimers();
      this.deskStore.set(null);
      this.resetTicketState();
      this.current.set(null);
    });
  }

  backToStep1(): void {
    this.deskStore.set(null);
  }

  private applySession(session: DeskSessionDto | null): void {
    this.deskStore.set(session);
    if (session && !session.endTime) {
      this.startTimers();
      this.loadQueue();
      this.loadCurrent();
    } else {
      this.stopTimers();
    }
  }

  private heartbeat(): void {
    this.deskProxy.heartbeat().subscribe({
      next: (s) => {
        const session = orNull(s);
        if (session && !session.endTime) {
          this.deskStore.set(session);
        } else {
          this.onSessionLost();
        }
      },
      error: (e) => this.checkSessionError(e)
    });
  }

  /** Si la API dice que la sesión de punto ya no existe, el badge pasa a "cerrada" y se vuelve al paso 1. */
  async checkSessionError(error: unknown): Promise<void> {
    const message = await readApiErrorMessage(error);
    if (message && (message === this.l('DeskSessionClosed') || message === this.l('DeskSessionRequired'))) {
      this.onSessionLost();
    }
  }

  private onSessionLost(): void {
    this.stopTimers();
    this.deskStore.markClosed();
    this.resetTicketState();
    this.current.set(null);
    this.queue.set([]);
  }

  private startTimers(): void {
    this.stopTimers();
    this.heartbeatTimer = setInterval(() => this.heartbeat(), DESK_HEARTBEAT_MS);
    this.queueTimer = setInterval(() => {
      if (this.step() === ServiceStep.Queue) {
        this.loadQueue(true);
      }
    }, QUEUE_REFRESH_MS);
  }

  private stopTimers(): void {
    if (this.heartbeatTimer) {
      clearInterval(this.heartbeatTimer);
      this.heartbeatTimer = null;
    }
    if (this.queueTimer) {
      clearInterval(this.queueTimer);
      this.queueTimer = null;
    }
  }

  // ---- Cola y turno en curso ----

  loadQueue(silent = false): void {
    if (this.queueInFlight) {
      return;
    }
    this.queueInFlight = true;
    if (!silent) {
      this.queueLoading.set(true);
      this.queueError.set(false);
    }
    this.attentionProxy
      .getMyQueue()
      .pipe(
        finalize(() => {
          this.queueInFlight = false;
          this.queueLoading.set(false);
        })
      )
      .subscribe({
        next: (r) => {
          this.queue.set(r.items ?? []);
          this.queueError.set(false);
        },
        error: (e) => {
          if (!silent) {
            this.queueError.set(true);
          }
          this.checkSessionError(e);
        }
      });
  }

  private loadCurrent(): void {
    this.attentionProxy.getCurrent().subscribe({
      next: (t) => this.setCurrent(orNull(t)),
      error: (e) => this.checkSessionError(e)
    });
  }

  private setCurrent(ticket: TicketDetailDto | null): void {
    const previous = this.currentAttention()?.id;
    this.current.set(ticket);
    if (this.currentAttention()?.id !== previous) {
      this.resetTicketState();
    }
  }

  take(item: QueueItemDto): void {
    this.withBusy(this.attentionProxy.start(new StartAttentionInput({ ticketId: item.ticketId })).pipe(switchMap(() => this.attentionProxy.getCurrent())), (t) =>
      this.setCurrent(orNull(t))
    );
  }

  issuedAt(value: QueueItemDto | TicketDetailDto | null): string {
    return value ? vmFormatInstant(value.issuedTime, 'time') : '';
  }

  // ---- Socio ----

  search(): void {
    this.searchForm.markAllAsTouched();
    if (this.searchForm.invalid) {
      return;
    }
    const identification = this.searchForm.controls.identification.value.trim();
    this.searching.set(true);
    this.foundMember.set(null);
    this.notFoundFor.set(null);
    this.registering.set(false);
    this.membersProxy
      .getByIdentification(identification)
      .pipe(finalize(() => this.searching.set(false)))
      .subscribe((m) => {
        const member = m?.id ? m : null;
        this.foundMember.set(member);
        this.notFoundFor.set(member ? null : identification);
      });
  }

  useMember(member: MemberDto): void {
    this.identify(member.id!);
  }

  startRegistration(): void {
    this.memberForm.reset();
    this.memberForm.controls.identification.setValue(this.notFoundFor() ?? '');
    this.memberForm.controls.identification.disable();
    this.registering.set(true);
  }

  register(): void {
    this.memberForm.markAllAsTouched();
    if (this.memberForm.invalid) {
      return;
    }
    this.withBusy(this.membersProxy.createOrEdit(memberFormToDto(this.memberForm)), (member) => {
      this.notify.success(this.l('SavedSuccessfully'));
      this.identify(member.id!);
    });
  }

  private identify(memberId: number): void {
    const attention = this.currentAttention();
    if (!attention) {
      return;
    }
    this.withBusy(
      this.attentionProxy.identifyMember(new IdentifyMemberInput({ attentionId: attention.id, memberId })).pipe(switchMap(() => this.attentionProxy.getCurrent())),
      (t) => this.current.set(orNull(t))
    );
  }

  // ---- Proceso y cierre ----

  onProcessDone(message: string): void {
    this.processResult.set(message);
  }

  addProcess(): void {
    const ticket = this.current();
    const attention = this.currentAttention();
    if (!ticket || !attention) {
      return;
    }
    const ref = this.modal.show(AddProcessDialogComponent, {
      class: 'modal-dialog-centered',
      initialState: { types: this.attentionTypes(), ticketCode: ticket.code ?? '' }
    });
    ref.content?.chosen.subscribe((typeId) => {
      // CA3: primero se finaliza la atención en curso y luego se agrega el proceso (un asesor, una sola ATE).
      this.withBusy(
        this.attentionProxy.complete(new Int32EntityDto({ id: attention.id })).pipe(
          switchMap(() => this.attentionProxy.addProcess(new AddProcessInput({ ticketId: ticket.id, attentionTypeId: typeId }))),
          switchMap(() => this.attentionProxy.getCurrent())
        ),
        (t) => this.setCurrent(orNull(t)),
        () => this.loadCurrent()
      );
    });
  }

  finish(): void {
    const ticket = this.current();
    const attention = this.currentAttention();
    if (!ticket || !attention) {
      return;
    }
    this.withBusy(this.attentionProxy.complete(new Int32EntityDto({ id: attention.id })), () => {
      this.notify.success(this.l('Service.Finished', ticket.code));
      this.backToQueue();
    });
  }

  noShow(): void {
    const ticket = this.current();
    const attention = this.currentAttention();
    if (!ticket || !attention) {
      return;
    }
    this.reasonDialog
      .open({
        title: this.l('Service.NoShowTitle'),
        subtitle: this.l('Service.NoShowHint', ticket.code),
        label: this.l('Tickets.AnnulReason'),
        confirmLabel: this.l('Tickets.Annul'),
        danger: true,
        icon: 'ki-cross-circle'
      })
      .subscribe((reason) => {
        if (!reason) {
          return;
        }
        this.withBusy(this.attentionProxy.annul(new AnnulAttentionInput({ attentionId: attention.id, reason })), () => {
          this.notify.success(this.l('Service.Annulled', ticket.code));
          this.backToQueue();
        });
      });
  }

  goToCurrent(): void {
    this.loadCurrent();
  }

  private backToQueue(): void {
    this.current.set(null);
    this.resetTicketState();
    this.loadQueue();
  }

  private resetTicketState(): void {
    this.processResult.set(null);
    this.foundMember.set(null);
    this.notFoundFor.set(null);
    this.registering.set(false);
    this.searchForm.reset();
  }

  private withBusy<T>(request: Observable<T>, next: (value: T) => void, onError?: () => void): void {
    this.busy.set(true);
    request.pipe(finalize(() => this.busy.set(false))).subscribe({
      next,
      error: (e) => {
        this.checkSessionError(e);
        onError?.();
      }
    });
  }
}
