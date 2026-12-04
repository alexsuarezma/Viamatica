import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn, VmConfirmService, VmNotifyService, VmOption } from '@shared/design-system';
import { PlanDto, PlanServiceProxy } from '@shared/service-proxies/service-proxies';
import { PLAN_VISIBLE_BENEFITS, PlanEditModalState } from '../models/plan.models';
import { PlanEditModalComponent } from './plan-edit-modal/plan-edit-modal.component';

/** Planes y beneficios (REQ-UI24 CA1): listado paginado en servidor, alta/edición en modal y borrado lógico. */
@Component({
  selector: 'app-plans',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './plans.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class PlansComponent extends AppComponentBase implements OnInit {
  private readonly planService = inject(PlanServiceProxy);
  private readonly modalService = inject(BsModalService);
  private readonly confirmService = inject(VmConfirmService);
  private readonly notifyService = inject(VmNotifyService);
  private readonly destroyRef = inject(DestroyRef);

  readonly pageSize = 10;
  readonly visibleBenefits = PLAN_VISIBLE_BENEFITS;

  readonly rows = signal<PlanDto[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly page = signal(1);
  readonly search = signal('');
  readonly statusFilter = new FormControl<boolean | null>(null);

  readonly canCreate = this.isGranted('Pages.Memberships.Plans.Create');
  readonly canEdit = this.isGranted('Pages.Memberships.Plans.Edit');
  readonly canDelete = this.isGranted('Pages.Memberships.Plans.Delete');

  readonly statusOptions: VmOption[] = [
    { value: true, label: this.l('Active') },
    { value: false, label: this.l('Inactive') }
  ];

  readonly columns: VmColumn[] = [
    { field: 'name', header: 'Plans.Plan' },
    { field: 'durationMonths', header: 'Plans.Duration', width: '140px' },
    { field: 'price', header: 'Plans.Price', align: 'end', width: '130px' },
    { field: 'benefits', header: 'Plans.Benefits' },
    { field: 'isActive', header: 'Status', width: '110px' }
  ];

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.statusFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reload());
    this.load();
  }

  reload(): void {
    this.page.set(1);
    this.load();
  }

  onPage(page: number): void {
    this.page.set(page);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.planService
      .getAll(
        this.statusFilter.value ?? undefined,
        this.search().trim() || undefined,
        undefined,
        (this.page() - 1) * this.pageSize,
        this.pageSize
      )
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.rows.set(result.items ?? []);
          this.total.set(result.totalCount);
        },
        error: () => this.error.set(true)
      });
  }

  create(): void {
    this.openModal({});
  }

  edit(plan: PlanDto): void {
    this.openModal({ planId: plan.id });
  }

  async delete(plan: PlanDto): Promise<void> {
    const confirmed = await this.confirmService.confirm(this.l('Plans.ConfirmDelete', plan.name), undefined, {
      danger: true,
      confirmText: this.l('Delete')
    });
    if (!confirmed) {
      return;
    }
    this.planService.delete(plan.id).subscribe(() => {
      this.notifyService.success(this.l('SuccessfullyDeleted'));
      if (this.rows().length === 1 && this.page() > 1) {
        this.page.update((p) => p - 1);
      }
      this.load();
    });
  }

  priceText(plan: PlanDto): string {
    return `$ ${plan.price.toFixed(2)}`;
  }

  private openModal(initialState: PlanEditModalState): void {
    const ref = this.modalService.show(PlanEditModalComponent, {
      class: 'modal-dialog-centered mw-650px',
      backdrop: 'static',
      initialState
    });
    ref.content?.saved.subscribe(() => this.load());
  }
}
