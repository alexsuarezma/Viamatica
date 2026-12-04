import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, computed, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmOption, VmValidators } from '@shared/design-system';
import { USER_NAME_MAX_LENGTH, USER_NAME_MIN_LENGTH } from '@shared/helpers/user-validation';
import {
  CreateOrEditUserDto,
  RoleLookupDto,
  UserAdministrationServiceProxy,
  UserListDto
} from '@shared/service-proxies/service-proxies';
import { USER_FORM_LIMITS, USER_PERMISSIONS, USER_STATUS } from '../models/user-status';

/**
 * Alta, edición y consulta de un usuario. `userId` y `readOnly` llegan por `initialState` de `BsModalService`.
 * Un error del servidor (p. ej. `EmailAlreadyExists`) lo muestra el interceptor de ABP y el modal sigue abierto.
 */
@Component({
  selector: 'app-user-form-modal',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './user-form-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class UserFormModalComponent extends AppComponentBase implements OnInit {
  readonly bsModalRef = inject(BsModalRef);
  private readonly proxy = inject(UserAdministrationServiceProxy);
  private readonly destroyRef = inject(DestroyRef);

  /** Usuario a editar o consultar; `null` = alta. */
  userId: number | null = null;
  readOnly = false;

  readonly saved = output<UserListDto>();

  readonly limits = USER_FORM_LIMITS;
  readonly userNameMax = USER_NAME_MAX_LENGTH;

  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly isEdit = signal(false);
  readonly statusId = signal<string | null>(null);
  readonly roles = signal<RoleLookupDto[]>([]);
  readonly password = signal('');

  readonly roleOptions = computed<VmOption[]>(() => this.roles().map((r) => ({ value: r.name, label: r.displayName ?? r.name ?? '' })));

  /** El alta del Supervisor (sin permiso de aprobar) queda pendiente. */
  readonly createsPending = !this.isGranted(USER_PERMISSIONS.approve);

  readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(USER_FORM_LIMITS.nameMax)] }),
    surname: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(USER_FORM_LIMITS.nameMax)] }),
    emailAddress: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(USER_FORM_LIMITS.emailMax)]
    }),
    identification: new FormControl('', { nonNullable: true, validators: [Validators.required, VmValidators.identification()] }),
    userName: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(USER_NAME_MIN_LENGTH),
        Validators.maxLength(USER_NAME_MAX_LENGTH),
        VmValidators.userName()
      ]
    }),
    roleName: new FormControl<string | null>(null, Validators.required),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required, VmValidators.password()] })
  });

  constructor(injector: Injector) {
    super(injector);
  }

  get title(): string {
    if (!this.isEdit()) {
      return this.l('CreateNewUser');
    }
    return this.readOnly ? this.l('Users.ViewUser') : this.l('EditUser');
  }

  get subtitle(): string {
    if (!this.isEdit()) {
      return this.createsPending ? this.l('Users.CreateSubtitleSupervisor') : this.l('User.RoleSingleHint');
    }
    return this.form.controls.userName.value;
  }

  ngOnInit(): void {
    this.form.controls.password.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => this.password.set(value ?? ''));

    if (this.userId === null) {
      this.proxy.getAssignableRoles().subscribe((result) => this.roles.set(result.items ?? []));
      return;
    }

    this.isEdit.set(true);
    this.form.controls.password.disable();
    if (this.readOnly) {
      this.form.disable();
    }
    this.loading.set(true);
    this.proxy
      .getForEdit(this.userId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((result) => {
        this.roles.set(result.assignableRoles ?? []);
        this.statusId.set(result.statusId ?? null);
        const user = result.user;
        this.form.patchValue({
          name: user.name,
          surname: user.surname,
          emailAddress: user.emailAddress,
          identification: user.identification,
          userName: user.userName,
          roleName: user.roleName
        });
        // Un rol no asignable (p. ej. Admin) se muestra igual en consulta
        if (user.roleName && !this.roles().some((r) => r.name === user.roleName)) {
          this.roles.update((list) => [...list, new RoleLookupDto({ id: 0, name: user.roleName, displayName: user.roleName })]);
        }
      });
  }

  save(): void {
    if (this.readOnly) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const dto = new CreateOrEditUserDto({
      id: this.userId ?? undefined,
      name: value.name.trim(),
      surname: value.surname.trim(),
      emailAddress: value.emailAddress.trim(),
      identification: value.identification.trim(),
      userName: value.userName.trim(),
      roleName: value.roleName ?? '',
      password: this.isEdit() ? undefined : value.password
    });

    this.saving.set(true);
    this.proxy
      .createOrEdit(dto)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((result) => {
        if (this.isEdit()) {
          this.notify.success(this.l('SavedSuccessfully'));
        } else if (result.statusId === USER_STATUS.pending) {
          this.notify.success(this.l('Users.CreatedPending'));
        } else {
          this.notify.success(this.l('Users.CreatedActive'));
        }
        this.saved.emit(result);
        this.bsModalRef.hide();
      });
  }
}
