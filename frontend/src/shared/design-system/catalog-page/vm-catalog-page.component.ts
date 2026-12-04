import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { PermissionCheckerService } from 'abp-ng2-module';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { VmLocalizer } from '../core/vm-localizer';
import { VmCellDirective, VmColumn, VmRowActionsDirective, VmSortEvent } from '../data-grid/vm-data-grid.models';
import { VmDataGridComponent } from '../data-grid/vm-data-grid.component';
import { VmPageToolbarComponent } from '../page-toolbar/vm-page-toolbar.component';
import { VmOption, VmSelectComponent } from '../select/vm-select.component';
import { VmConfirmService } from '../services/vm-confirm.service';
import { VmNotifyService } from '../services/vm-notify.service';
import { VmStatusBadgeComponent } from '../status-badge/vm-status-badge.component';
import { VmCatalogEditModalComponent } from '../catalog-edit-modal/vm-catalog-edit-modal.component';
import { VmCatalogConfig, VmCatalogEditState, VmCatalogItem } from './vm-catalog-page.models';

/**
 * Pantalla genérica de catálogo (S-50): buscador, filtro de estado (si aplica), grid paginado en servidor,
 * modal de alta/edición y borrado lógico. Los registros de sistema no se eliminan ni cambian de código.
 */
@Component({
  selector: 'vm-catalog-page',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    VmCellDirective,
    VmDataGridComponent,
    VmPageToolbarComponent,
    VmRowActionsDirective,
    VmSelectComponent,
    VmStatusBadgeComponent
  ],
  templateUrl: './vm-catalog-page.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmCatalogPageComponent implements OnInit {
  readonly i18n = inject(VmLocalizer);
  private readonly permissions = inject(PermissionCheckerService);
  private readonly modalService = inject(BsModalService);
  private readonly confirmService = inject(VmConfirmService);
  private readonly notify = inject(VmNotifyService);
  private readonly destroyRef = inject(DestroyRef);

  readonly config = input.required<VmCatalogConfig>();
  readonly pageSize = input(10);

  readonly rows = signal<VmCatalogItem[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly page = signal(1);
  readonly search = signal('');
  readonly sort = signal<VmSortEvent>({ field: 'id', direction: 'asc' });
  readonly statusFilter = new FormControl<boolean | null>(null);

  readonly canCreate = computed(() => this.permissions.isGranted(this.config().permission + '.Create'));
  readonly canEdit = computed(() => this.permissions.isGranted(this.config().permission + '.Edit'));
  readonly canDelete = computed(() => this.permissions.isGranted(this.config().permission + '.Delete'));

  readonly statusOptions: VmOption[] = [
    { value: true, label: this.i18n.l('Active') },
    { value: false, label: this.i18n.l('Inactive') }
  ];

  readonly columns = computed<VmColumn[]>(() => {
    const config = this.config();
    const columns: VmColumn[] = [];
    if (config.keyType === 'text3') {
      columns.push({ field: 'id', header: 'Catalog.Code', sortable: true, width: '120px' });
    } else {
      columns.push({ field: 'id', header: 'Catalog.Id', sortable: true, width: '90px' });
      if (config.hasCode) {
        columns.push({ field: 'code', header: 'Catalog.Code', width: '120px' });
      }
    }
    columns.push({ field: 'description', header: 'Catalog.Description', sortable: true });
    columns.push({ field: 'isSystem', header: 'Catalog.Origin', width: '160px' });
    if (config.hasActive) {
      columns.push({ field: 'isActive', header: 'Status', width: '120px' });
    }
    return columns;
  });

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

  onSort(event: VmSortEvent): void {
    this.sort.set(event);
    this.reload();
  }

  load(): void {
    const config = this.config();
    const { field, direction } = this.sort();
    this.loading.set(true);
    this.error.set(false);
    config.dataSource
      .getAll({
        filter: this.search().trim() || undefined,
        isActive: config.hasActive ? this.statusFilter.value ?? undefined : undefined,
        sorting: `${field === 'description' ? 'Description' : 'Id'} ${direction}`,
        skipCount: (this.page() - 1) * this.pageSize(),
        maxResultCount: this.pageSize()
      })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.rows.set(result.items);
          this.total.set(result.totalCount);
        },
        error: () => this.error.set(true)
      });
  }

  create(): void {
    this.openModal(null);
  }

  edit(item: VmCatalogItem): void {
    this.openModal(item.id);
  }

  async delete(item: VmCatalogItem): Promise<void> {
    if (item.isSystem) {
      return;
    }
    const confirmed = await this.confirmService.confirm(this.i18n.l('Catalog.ConfirmDelete', item.description), undefined, {
      danger: true,
      confirmText: this.i18n.l('Delete')
    });
    if (!confirmed) {
      return;
    }
    this.config()
      .dataSource.delete(item.id)
      .subscribe(() => {
        this.notify.success(this.i18n.l('SuccessfullyDeleted'));
        if (this.rows().length === 1 && this.page() > 1) {
          this.page.update((p) => p - 1);
        }
        this.load();
      });
  }

  private openModal(itemId: VmCatalogEditState['itemId']): void {
    const initialState: VmCatalogEditState = { config: this.config(), itemId };
    const ref = this.modalService.show(VmCatalogEditModalComponent, {
      class: 'modal-dialog-centered mw-450px',
      backdrop: 'static',
      initialState
    });
    ref.content?.saved.subscribe(() => this.load());
  }
}
