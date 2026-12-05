import { ChangeDetectionStrategy, Component, Injector, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import moment from 'moment';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn, VmConfirmService, VmOption } from '@shared/design-system';
import {
  ChangeUserStatusInput,
  Int64EntityDto,
  RoleLookupDto,
  UserAdministrationServiceProxy,
  UserListDto,
  UserStatusServiceProxy
} from '@shared/service-proxies/service-proxies';
import { ImportDialogComponent } from '@shared/import';
import { USER_IMPORT } from './models/user-import';
import { USER_PERMISSIONS, USER_STATUS } from './models/user-status';
import { UserFormModalComponent } from './user-form-modal/user-form-modal.component';
import { UserRejectModalComponent } from './user-reject-modal/user-reject-modal.component';

/** Usuarios (handoff `security-users.md`): Admin ve y gestiona todos; Supervisor sólo ve los que creó. */
@Component({
  selector: 'app-users',
  standalone: true,
  imports: [FormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './users.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UsersComponent extends AppComponentBase implements OnInit {
  private readonly proxy = inject(UserAdministrationServiceProxy);
  private readonly statusProxy = inject(UserStatusServiceProxy);
  private readonly modalService = inject(BsModalService);
  private readonly confirmService = inject(VmConfirmService);

  readonly status = USER_STATUS;
  readonly pageSize = 10;

  /** Vista completa del Admin (edita y aprueba); el Supervisor sólo consulta y crea. */
  readonly isAdminView = this.isGranted(USER_PERMISSIONS.edit) || this.isGranted(USER_PERMISSIONS.approve);
  readonly canCreate = this.isGranted(USER_PERMISSIONS.create);
  readonly canEdit = this.isGranted(USER_PERMISSIONS.edit);
  readonly canDelete = this.isGranted(USER_PERMISSIONS.delete);
  readonly canApprove = this.isGranted(USER_PERMISSIONS.approve);
  readonly canChangeStatus = this.isGranted(USER_PERMISSIONS.changeStatus);
  readonly canImport = this.isGranted(USER_PERMISSIONS.import);

  readonly search = signal('');
  readonly statusId = signal<string | null>(null);
  readonly roleName = signal<string | null>(null);
  readonly lockedOnly = signal(false);
  readonly page = signal(1);

  readonly rows = signal<UserListDto[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly pendingCount = signal(0);
  /** Id del usuario con una acción en curso (deshabilita sus botones). */
  readonly busyId = signal<number | null>(null);

  readonly statusOptions = signal<VmOption[]>([]);
  readonly roles = signal<RoleLookupDto[]>([]);
  readonly roleOptions = computed<VmOption[]>(() => this.roles().map((r) => ({ value: r.name, label: r.displayName ?? r.name })));

  readonly hasFilters = computed(() => !!this.search() || !!this.statusId() || !!this.roleName() || this.lockedOnly());

  readonly columns: VmColumn[] = this.isAdminView
    ? [
        { field: 'user', header: 'UserName' },
        { field: 'emailAddress', header: 'EmailAddress' },
        { field: 'roleName', header: 'Users.Role' },
        { field: 'status', header: 'Users.Status' },
        { field: 'session', header: 'Users.Session' },
        { field: 'creatorUserName', header: 'Users.CreatedBy' }
      ]
    : [
        { field: 'user', header: 'UserName' },
        { field: 'roleName', header: 'Users.Role' },
        { field: 'status', header: 'Users.Status' },
        { field: 'creationTime', header: 'Users.CreationTime' },
        { field: 'approval', header: 'Users.Approval' }
      ];

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.statusProxy.getLookup().subscribe((result) =>
      this.statusOptions.set((result.items ?? []).map((s) => ({ value: s.id, label: s.displayName ?? s.id ?? '' })))
    );
    if (this.canCreate) {
      this.proxy.getAssignableRoles().subscribe((result) => this.roles.set(result.items ?? []));
    }
    this.load();
    this.loadPendingCount();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.proxy
      .getAll(
        this.statusId() ?? undefined,
        this.roleName() ?? undefined,
        this.lockedOnly() ? true : undefined,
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

  applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  onStatusFilter(value: string | null): void {
    this.statusId.set(value);
    this.applyFilters();
  }

  onRoleFilter(value: string | null): void {
    this.roleName.set(value);
    this.applyFilters();
  }

  onLockedFilter(value: boolean): void {
    this.lockedOnly.set(value);
    this.applyFilters();
  }

  showPending(): void {
    this.statusId.set(USER_STATUS.pending);
    this.applyFilters();
  }

  clearFilters(): void {
    this.search.set('');
    this.statusId.set(null);
    this.roleName.set(null);
    this.lockedOnly.set(false);
    this.applyFilters();
  }

  onPageChange(page: number): void {
    this.page.set(page);
    this.load();
  }

  roleLabel(name: string | undefined): string {
    return this.roles().find((r) => r.name === name)?.displayName ?? name ?? '';
  }

  formatDate(value: moment.Moment | undefined): string {
    return value ? value.format('DD/MM/YYYY HH:mm') : '';
  }

  /** El usuario en sesión no puede modificarse a sí mismo (`CannotModifyProtectedUser`). */
  isSelf(row: UserListDto): boolean {
    return row.id === this.appSession.userId;
  }

  create(): void {
    this.openForm();
  }

  /** Carga masiva (F5-02). Quien no puede aprobar ve el aviso de que los usuarios quedarán pendientes. */
  openImport(): void {
    const config = this.canApprove ? USER_IMPORT : { ...USER_IMPORT, noteKeys: [...(USER_IMPORT.noteKeys ?? []), 'Import.SupervisorPendingNote'] };
    const ref = this.modalService.show(ImportDialogComponent, {
      class: 'modal-lg modal-dialog-centered',
      backdrop: 'static',
      initialState: { config }
    });
    ref.content?.imported.subscribe(() => this.refreshAll());
  }

  edit(row: UserListDto): void {
    this.openForm(row.id, false);
  }

  view(row: UserListDto): void {
    this.openForm(row.id, true);
  }

  reject(row: UserListDto): void {
    const ref = this.modalService.show(UserRejectModalComponent, {
      class: 'modal-dialog-centered',
      initialState: { userId: row.id, userName: row.userName ?? '' }
    });
    ref.content?.saved.subscribe(() => this.refreshAll());
  }

  approve(row: UserListDto): void {
    this.run(row, () => this.proxy.approve(new Int64EntityDto({ id: row.id })), this.l('Users.Approved', row.userName));
  }

  activate(row: UserListDto): void {
    this.changeStatus(row, USER_STATUS.active);
  }

  async deactivate(row: UserListDto): Promise<void> {
    const ok = await this.confirmService.confirm(this.l('Users.ConfirmDeactivate', row.userName), this.l('Users.Deactivate'), {
      danger: true,
      confirmText: this.l('Users.Deactivate')
    });
    if (ok) {
      this.changeStatus(row, USER_STATUS.inactive);
    }
  }

  async block(row: UserListDto): Promise<void> {
    const ok = await this.confirmService.confirm(this.l('Users.ConfirmBlock', row.userName), this.l('Users.Block'), {
      danger: true,
      confirmText: this.l('Users.Block')
    });
    if (ok) {
      this.changeStatus(row, USER_STATUS.blocked);
    }
  }

  unlock(row: UserListDto): void {
    this.run(row, () => this.proxy.unlock(new Int64EntityDto({ id: row.id })), this.l('Users.Unlocked', row.userName));
  }

  async remove(row: UserListDto): Promise<void> {
    const ok = await this.confirmService.confirm(this.l('UserDeleteWarningMessage', row.userName), this.l('Delete'), {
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
        this.refreshAll();
      });
  }

  private changeStatus(row: UserListDto, statusId: string): void {
    this.run(row, () => this.proxy.changeStatus(new ChangeUserStatusInput({ id: row.id, statusId })), this.l('SavedSuccessfully'));
  }

  private run(row: UserListDto, call: () => ReturnType<UserAdministrationServiceProxy['approve']>, successMessage: string): void {
    this.busyId.set(row.id);
    call()
      .pipe(finalize(() => this.busyId.set(null)))
      .subscribe(() => {
        this.notify.success(successMessage);
        this.refreshAll();
      });
  }

  private openForm(id?: number, readOnly = false): void {
    const ref = this.modalService.show(UserFormModalComponent, {
      class: 'modal-lg modal-dialog-centered',
      initialState: { userId: id ?? null, readOnly }
    });
    ref.content?.saved.subscribe(() => this.refreshAll());
  }

  private refreshAll(): void {
    this.load();
    this.loadPendingCount();
  }

  private loadPendingCount(): void {
    if (!this.canApprove) {
      return;
    }
    this.proxy.getPendingApprovals(undefined, 0, 1).subscribe((result) => this.pendingCount.set(result.totalCount));
  }
}
