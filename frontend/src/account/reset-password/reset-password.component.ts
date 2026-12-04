import { ChangeDetectionStrategy, Component, Injector, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmValidators } from '@shared/design-system';
import { AccountServiceProxy, ResetPasswordInput } from '@shared/service-proxies/service-proxies';

type ResetState = 'form' | 'success' | 'invalidLink';

/**
 * Restablecer contraseña desde el enlace del correo (`?userId=&resetCode=`, REQ-UI02 CA2/CA3).
 * Enlace ausente, vencido o usado → estado "enlace no válido" con CTA a `forgot-password`.
 */
@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, ...VM_DESIGN_SYSTEM],
  templateUrl: './reset-password.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ResetPasswordComponent extends AppComponentBase {
  private readonly accountService = inject(AccountServiceProxy);
  private readonly route = inject(ActivatedRoute);

  private readonly userId: number | null;
  private readonly resetCode: string | null;

  readonly form = new FormGroup({
    password: new FormControl('', { nonNullable: true, validators: [Validators.required, VmValidators.password()] }),
    confirmPassword: new FormControl('', { nonNullable: true, validators: [Validators.required, (c) => this.passwordsMatch(c)] })
  });

  readonly state = signal<ResetState>('form');
  readonly saving = signal(false);
  /** Error del servidor distinto de "enlace no válido" (p. ej. reglas de la contraseña). */
  readonly serverError = signal<string | null>(null);

  readonly password = toSignal(this.form.controls.password.valueChanges, { initialValue: '' });
  private readonly formStatus = toSignal(this.form.statusChanges, { initialValue: this.form.status });
  readonly canSave = computed(() => this.formStatus() === 'VALID' && !this.saving());

  constructor(injector: Injector) {
    super(injector);
    const params = this.route.snapshot.queryParamMap;
    const userId = Number(params.get('userId'));
    this.userId = Number.isInteger(userId) && userId > 0 ? userId : null;
    this.resetCode = params.get('resetCode') || null;
    if (!this.userId || !this.resetCode) {
      this.state.set('invalidLink');
    }
  }

  submit(): void {
    if (this.form.invalid || !this.userId || !this.resetCode) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.serverError.set(null);
    this.form.disable({ emitEvent: false });
    const input = new ResetPasswordInput({
      userId: this.userId,
      resetCode: this.resetCode,
      password: this.form.controls.password.value
    });
    this.accountService
      .resetPassword(input)
      .pipe(
        finalize(() => {
          this.saving.set(false);
          this.form.enable({ emitEvent: false });
        })
      )
      .subscribe({
        next: () => {
          this.state.set('success');
          this.notify.success(this.l('PasswordResetSuccess'));
        },
        error: (error: unknown) => this.handleError(error)
      });
  }

  private handleError(error: unknown): void {
    const message = this.serverMessage(error);
    if (message === this.l('InvalidPasswordResetCode')) {
      this.state.set('invalidLink');
      return;
    }
    this.serverError.set(message || this.l('RequestFailedTryLater'));
  }

  /** Mensaje de `{ error: { message } }` de ABP dentro de la `ApiException` del proxy. */
  private serverMessage(error: unknown): string | null {
    const response = (error as { response?: unknown })?.response;
    if (typeof response !== 'string' || !response) {
      return null;
    }
    try {
      return (JSON.parse(response) as { error?: { message?: string } })?.error?.message ?? null;
    } catch {
      return null;
    }
  }

  private passwordsMatch(control: AbstractControl): ValidationErrors | null {
    return VmValidators.matchField('password')(control) ? { passwordsDoNotMatch: this.l('PasswordsDoNotMatch') } : null;
  }
}
