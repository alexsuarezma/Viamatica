import { ChangeDetectionStrategy, Component, Injector, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn, VmConfirmService, VmOption } from '@shared/design-system';
import { ChangeFrontDeskStatusInput, FrontDeskDto, FrontDeskServiceProxy } from '@shared/service-proxies/service-proxies';
import { FRONT_DESK_PERMISSIONS, MAX_ADVISORS_PER_DESK } from './models/front-desk.constants';
import { FrontDeskFormModalComponent } from './front-desk-form-modal/front-desk-form-modal.component';

/** Puntos de atención (handoff `attention-front-desks.md`): datos maestros del Admin. */
@Component({
  selector: 'app-front-desks',
  standalone: true,
  imports: [FormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './front-desks.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FrontDesksComponent extends AppComponentBase implements OnInit {
  private readonly proxy = inject(FrontDeskServiceProxy);
  private readonly modalService = inject(BsModalService);
  private readonly confirmService = inject(VmConfirmService);

  readonly maxAdvisors = MAX_ADVISORS_PER_DESK;
  readonly pageSize = 10;

  readonly canCreate = this.isGranted(FRONT_DESK_PERMISSIONS.create);
  readonly canEdit = this.isGranted(FRONT_DESK_PERMISSIONS.edit);
  readonly canDelete = this.isGranted(FRONT_DESK_PERMISSIONS.delete);
  readonly canChangeStatus = this.isGranted(FRONT_DESK_PERMISSIONS.changeStatus);

  readonly search = signal('');
  readonly isActive = signal<boolean | null>(null);
  readonly page = signal(1);

  readonly rows = signal<FrontDeskDto[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly busyId = signal<number | null>(null);

  readonly hasFilters = computed(() => !!this.search() || this.isActive() !== null);
  /** Sin puntos y sin filtros: estado vacío con CTA en lugar del grid. */
  readonly isEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0 && !this.hasFilters());

  readonly statusOptions: VmOption[] = [
    { value: true, label: this.l('FrontDesks.StatusActive') },
    { value: false, label: this.l('FrontDesks.StatusInactive') }
  ];

  readonly columns: VmColumn[] = [
    { field: 'name', header: 'FrontDesks.Name' },
    { field: 'status', header: 'FrontDesks.Status' },
    { field: 'advisors', header: 'FrontDesks.AssignedAdvisors' },
    { field: 'session', header: 'FrontDesks.OpenSession' }
  ];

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
      .getAll(this.isActive() ?? undefined, this.search().trim() || undefined, undefined, (this.page() - 1) * this.pageSize, this.pageSize)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.rows.set(result.items ?? []);
          this.total.set(result.totalCount);
        },
        error: () => this.error.set(true)
      });
  }

  applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  onStatusFilter(value: boolean | null): void {
    this.isActive.set(value);
    this.applyFilters();
  }

  clearFilters(): void {
    this.search.set('');
    this.isActive.set(null);
    this.applyFilters();
  }

  onPageChange(page: number): void {
    this.page.set(page);
    this.load();
  }

  create(): void {
    this.openForm(null);
  }

  edit(row: FrontDeskDto): void {
    this.openForm(row.id);
  }

  toggleStatus(row: FrontDeskDto): void {
    this.busyId.set(row.id);
    this.proxy
      .changeStatus(new ChangeFrontDeskStatusInput({ id: row.id, isActive: !row.isActive }))
      .pipe(finalize(() => this.busyId.set(null)))
      .subscribe(() => {
        this.notify.success(this.l('SavedSuccessfully'));
        this.load();
      });
  }

  async remove(row: FrontDeskDto): Promise<void> {
    const ok = await this.confirmService.confirm(this.l('FrontDesks.ConfirmDelete', row.name), this.l('Delete'), {
      danger: true,
      confirmText: this.l('Delete')
    });
    if (!ok) {
      return;
    }
    this.busyId.set(row.id);
    this.proxy
      .delete(row.id)
      .pipe(finalize(() => this.busyId.set(null)))
      .subscribe(() => {
        this.notify.success(this.l('SuccessfullyDeleted'));
        this.load();
      });
  }

  private openForm(id: number | null): void {
    const ref = this.modalService.show(FrontDeskFormModalComponent, {
      class: 'modal-dialog-centered mw-450px',
      initialState: { deskId: id }
    });
    ref.content?.saved.subscribe(() => this.load());
  }
}
