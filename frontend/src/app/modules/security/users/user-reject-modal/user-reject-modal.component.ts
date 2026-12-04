import { ChangeDetectionStrategy, Component, Injector, inject, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM } from '@shared/design-system';
import { RejectUserInput, UserAdministrationServiceProxy, UserListDto } from '@shared/service-proxies/service-proxies';
import { USER_FORM_LIMITS } from '../models/user-status';

/** Rechazo de un usuario pendiente con motivo obligatorio (1–250). `userId`/`userName` llegan por `initialState`. */
@Component({
  selector: 'app-user-reject-modal',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './user-reject-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UserRejectModalComponent extends AppComponentBase {
  readonly bsModalRef = inject(BsModalRef);
  private readonly proxy = inject(UserAdministrationServiceProxy);

  userId = 0;
  userName = '';

  readonly saved = output<UserListDto>();

  readonly maxLength = USER_FORM_LIMITS.rejectReasonMax;
  readonly saving = signal(false);
  readonly length = signal(0);

  readonly reason = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(USER_FORM_LIMITS.rejectReasonMax)]
  });

  readonly form = new FormGroup({ reason: this.reason });

  constructor(injector: Injector) {
    super(injector);
  }

  onInput(): void {
    this.length.set(this.reason.value.length);
  }

  get showError(): boolean {
    return this.reason.invalid && (this.reason.touched || this.reason.dirty);
  }

  save(): void {
    const reason = this.reason.value.trim();
    if (!reason) {
      this.reason.setValue('');
    }
    if (this.reason.invalid || !reason) {
      this.reason.markAsTouched();
      return;
    }
    this.saving.set(true);
    this.proxy
      .reject(new RejectUserInput({ id: this.userId, reason }))
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((result) => {
        this.notify.success(this.l('Users.Rejected', this.userName));
        this.saved.emit(result);
        this.bsModalRef.hide();
      });
  }
}
