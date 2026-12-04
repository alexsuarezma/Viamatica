import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, signal } from '@angular/core';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmConfirmService, VmDeskCardData, VmDeskCardUnassignEvent } from '@shared/design-system';
import {
  AdvisorLookupDto,
  AssignAdvisorInput,
  DeskAssignmentServiceProxy,
  DeskBoardItemDto,
  DeskSessionServiceProxy,
  Int32EntityDto
} from '@shared/service-proxies/service-proxies';
import { MAX_ADVISORS_PER_DESK } from '../front-desks/models/front-desk.constants';
import { DESK_ASSIGNMENT_PERMISSIONS } from './models/desk-assignment.constants';
import { AssignAdvisorModalComponent } from './assign-advisor-modal/assign-advisor-modal.component';

/** Tablero de asignación de asesores a puntos (handoff `attention-desk-assignments.md`, sólo Supervisor). */
@Component({
  selector: 'app-desk-assignments',
  standalone: true,
  imports: [...VM_DESIGN_SYSTEM],
  templateUrl: './desk-assignments.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DeskAssignmentsComponent extends AppComponentBase implements OnInit {
  private readonly proxy = inject(DeskAssignmentServiceProxy);
  private readonly sessionProxy = inject(DeskSessionServiceProxy);
  private readonly modalService = inject(BsModalService);
  private readonly confirmService = inject(VmConfirmService);

  readonly maxAdvisors = MAX_ADVISORS_PER_DESK;
  readonly canAssign = this.isGranted(DESK_ASSIGNMENT_PERMISSIONS.assign);
  readonly canUnassign = this.isGranted(DESK_ASSIGNMENT_PERMISSIONS.unassign);
  readonly canForceClose = this.isGranted(DESK_ASSIGNMENT_PERMISSIONS.forceClose);

  readonly desks = signal<DeskBoardItemDto[]>([]);
  readonly advisors = signal<AdvisorLookupDto[]>([]);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly loaded = signal(false);
  /** Punto con una operación en curso. */
  readonly busyDeskId = signal<number | null>(null);

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.proxy
      .getDeskBoard()
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.desks.set(result.items ?? []);
          this.loaded.set(true);
        },
        error: () => this.error.set(true)
      });
    this.proxy.getAssignableAdvisors().subscribe((result) => this.advisors.set(result.items ?? []));
  }

  assign(desk: VmDeskCardData): void {
    const ref = this.modalService.show(AssignAdvisorModalComponent, {
      class: 'modal-dialog-centered mw-450px',
      initialState: { deskId: desk.deskId, deskName: desk.deskName ?? '', advisors: this.advisors() }
    });
    ref.content?.saved.subscribe(() => this.load());
    // Errores de negocio (`DeskMaxAdvisorsReached`, `DeskConcurrentModification`…): el tablero puede estar desactualizado
    ref.content?.failed.subscribe(() => this.load());
  }

  async unassign(event: VmDeskCardUnassignEvent): Promise<void> {
    const name = event.advisor.fullName || event.advisor.userName;
    const ok = await this.confirmService.confirm(
      this.l('DeskAssignments.ConfirmUnassign', name, event.desk.deskName),
      this.l('DeskAssignments.Unassign'),
      { danger: true, confirmText: this.l('DeskAssignments.Unassign') }
    );
    if (!ok) {
      return;
    }
    this.busyDeskId.set(event.desk.deskId);
    this.proxy
      .unassign(new AssignAdvisorInput({ deskId: event.desk.deskId, userId: event.advisor.userId }))
      .pipe(finalize(() => this.busyDeskId.set(null)))
      .subscribe({
        next: () => {
          this.notify.success(this.l('DeskAssignments.Unassigned', name, event.desk.deskName));
          this.load();
        },
        error: () => this.load()
      });
  }

  async forceClose(desk: VmDeskCardData): Promise<void> {
    const session = desk.openSession;
    if (!session) {
      return;
    }
    const ok = await this.confirmService.confirm(
      this.l('DeskAssignments.ConfirmForceClose', session.userName),
      this.l('DeskAssignments.ForceClose'),
      { danger: true, confirmText: this.l('DeskAssignments.ForceClose') }
    );
    if (!ok) {
      return;
    }
    this.busyDeskId.set(desk.deskId);
    this.sessionProxy
      .forceClose(new Int32EntityDto({ id: session.deskSessionId }))
      .pipe(finalize(() => this.busyDeskId.set(null)))
      .subscribe({
        next: () => {
          this.notify.success(this.l('DeskAssignments.SessionClosed', desk.deskName));
          this.load();
        },
        error: () => this.load()
      });
  }
}
