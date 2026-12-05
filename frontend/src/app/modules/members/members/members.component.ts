import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { BsModalService } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import {
  VM_DESIGN_SYSTEM,
  VmColumn,
  VmConfirmService,
  VmOption
} from '@shared/design-system';
import { ChangeMemberStatusInput, MemberListDto, MemberServiceProxy } from '@shared/service-proxies/service-proxies';
import { MemberEditDialogComponent } from '../member-edit-dialog/member-edit-dialog.component';
import { MemberHistoryDialogComponent } from '../member-history-dialog/member-history-dialog.component';
import { ImportDialogComponent } from '@shared/import';
import { MEMBER_IMPORT } from '../models/member-import';

/** Socios (F4-08, handoff `members-members.md`): listado paginado en servidor, alta/edición, estado, historial. */
@Component({
  selector: 'app-members',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './members.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class MembersComponent extends AppComponentBase implements OnInit {
  private readonly membersProxy = inject(MemberServiceProxy);
  private readonly modal = inject(BsModalService);
  private readonly confirm = inject(VmConfirmService);
  private readonly destroyRef = inject(DestroyRef);

  readonly columns: VmColumn[] = [
    { field: 'fullName', header: 'Members.Member' },
    { field: 'contact', header: 'Members.Contact' },
    { field: 'membership', header: 'Members.CurrentMembership' },
    { field: 'isActive', header: 'Members.Status', width: '120px' }
  ];

  readonly statusOptions: VmOption<boolean>[] = [
    { value: true, label: this.l('Members.Active') },
    { value: false, label: this.l('Members.Inactive') }
  ];

  readonly rows = signal<MemberListDto[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly error = signal(false);
  readonly page = signal(1);
  readonly pageSize = 10;
  readonly search = signal('');
  readonly statusFilter = new FormControl<boolean | null>(null);

  readonly canCreate = this.isGranted('Pages.Members.Members.Create');
  readonly canEdit = this.isGranted('Pages.Members.Members.Edit');
  readonly canDelete = this.isGranted('Pages.Members.Members.Delete');
  readonly canChangeStatus = this.isGranted('Pages.Members.Members.ChangeStatus');
  readonly canImport = this.isGranted('Pages.Members.Members.Import');

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.statusFilter.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.applyFilters());
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.membersProxy
      .getAll(this.statusFilter.value ?? undefined, this.search().trim() || undefined, undefined, (this.page() - 1) * this.pageSize, this.pageSize)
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

  changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  create(): void {
    this.openEditor(null);
  }

  /** Carga masiva (F5-02): al terminar refresca el grid. */
  openImport(): void {
    const ref = this.modal.show(ImportDialogComponent, {
      class: 'modal-lg modal-dialog-centered',
      backdrop: 'static',
      initialState: { config: MEMBER_IMPORT }
    });
    ref.content?.imported.subscribe(() => this.applyFilters());
  }

  edit(member: MemberListDto): void {
    this.openEditor(member.id);
  }

  history(member: MemberListDto): void {
    this.modal.show(MemberHistoryDialogComponent, { class: 'modal-lg', initialState: { memberId: member.id } });
  }

  async toggleStatus(member: MemberListDto): Promise<void> {
    const activate = !member.isActive;
    if (!activate) {
      const ok = await this.confirm.confirm(this.l('Members.ConfirmDeactivate', member.fullName), this.l('Members.Deactivate'), {
        confirmText: this.l('Members.Deactivate'),
        danger: true
      });
      if (!ok) {
        return;
      }
    }
    this.membersProxy.changeStatus(new ChangeMemberStatusInput({ id: member.id, isActive: activate })).subscribe(() => {
      this.notify.success(this.l('Members.Updated'));
      this.load();
    });
  }

  async remove(member: MemberListDto): Promise<void> {
    const ok = await this.confirm.confirm(this.l('Members.ConfirmDelete', member.fullName), this.l('Delete'), { danger: true, confirmText: this.l('Delete') });
    if (!ok) {
      return;
    }
    this.membersProxy.delete(member.id).subscribe(() => {
      this.notify.success(this.l('SuccessfullyDeleted'));
      if (this.rows().length === 1 && this.page() > 1) {
        this.page.update((p) => p - 1);
      }
      this.load();
    });
  }

  private openEditor(memberId: number | null): void {
    const ref = this.modal.show(MemberEditDialogComponent, { class: 'modal-dialog-centered mw-650px', initialState: { memberId } });
    ref.content?.saved.subscribe(() => this.load());
  }
}
