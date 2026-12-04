import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, output, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VmBusyDirective, VmModalFooterComponent, VmModalHeaderComponent } from '@shared/design-system';
import { MemberDto, MemberServiceProxy } from '@shared/service-proxies/service-proxies';
import { MemberFormComponent } from '../member-form/member-form.component';
import { buildMemberForm, memberFormToDto, patchMemberForm } from '../models/member-form';

/** Modal de alta/edición de socio (640 px, 2 columnas). `initialState: { memberId }` para editar. */
@Component({
  selector: 'app-member-edit-dialog',
  standalone: true,
  imports: [ReactiveFormsModule, VmModalHeaderComponent, VmModalFooterComponent, VmBusyDirective, MemberFormComponent],
  templateUrl: './member-edit-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class MemberEditDialogComponent extends AppComponentBase implements OnInit {
  readonly modalRef = inject(BsModalRef);
  private readonly members = inject(MemberServiceProxy);

  /** Lo asigna `initialState` (vacío = alta). */
  memberId: number | null = null;

  readonly form = buildMemberForm();
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly initials = signal('');

  readonly saved = output<MemberDto>();

  constructor(injector: Injector) {
    super(injector);
  }

  get isEdit(): boolean {
    return !!this.memberId;
  }

  ngOnInit(): void {
    if (!this.memberId) {
      return;
    }
    this.form.controls.identification.disable();
    this.loading.set(true);
    this.members
      .getForEdit(this.memberId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((member) => {
        patchMemberForm(this.form, member);
        this.initials.set(`${member.firstName?.charAt(0) ?? ''}${member.lastName?.charAt(0) ?? ''}`.toUpperCase());
      });
  }

  save(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }
    this.saving.set(true);
    this.members
      .createOrEdit(memberFormToDto(this.form, this.memberId))
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((member) => {
        this.notify.success(this.l(this.isEdit ? 'Members.Updated' : 'SavedSuccessfully'));
        this.saved.emit(member);
        this.modalRef.hide();
      });
  }
}
