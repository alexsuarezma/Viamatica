import { ChangeDetectionStrategy, Component, DestroyRef, Injector, computed, inject, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM } from '@shared/design-system';
import { AccountServiceProxy, SendPasswordResetCodeInput } from '@shared/service-proxies/service-proxies';

/** Segundos que el botón "Reenviar enlace" queda deshabilitado tras cada envío. */
const RESEND_COOLDOWN_SECONDS = 60;
/** usuario@dominio.tld, sin espacios. */
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/**
 * Recuperar contraseña (REQ-UI02, S-18). La respuesta es siempre neutra: no revela si el correo existe.
 * Sólo un fallo de red/servidor muestra la alerta de error.
 */
@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, ...VM_DESIGN_SYSTEM],
  templateUrl: './forgot-password.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ForgotPasswordComponent extends AppComponentBase {
  private readonly accountService = inject(AccountServiceProxy);
  private readonly destroyRef = inject(DestroyRef);
  private cooldownTimer: ReturnType<typeof setInterval> | null = null;

  readonly form = new FormGroup({
    emailAddress: new FormControl('', {
      nonNullable: true,
      validators: [(c) => this.emailRequired(c), (c) => this.emailFormat(c), Validators.maxLength(256)]
    })
  });

  readonly sending = signal(false);
  readonly sent = signal(false);
  readonly failed = signal(false);
  readonly cooldown = signal(0);

  readonly resendLabel = computed(() => {
    const seconds = this.cooldown();
    if (seconds <= 0) {
      return this.l('ResendLink');
    }
    return this.l('ResendLinkIn', `0:${String(seconds).padStart(2, '0')}`);
  });

  constructor(injector: Injector) {
    super(injector);
    this.destroyRef.onDestroy(() => this.stopCooldown());
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.send();
  }

  resend(): void {
    if (this.cooldown() > 0 || this.sending()) {
      return;
    }
    this.send();
  }

  private send(): void {
    this.sending.set(true);
    this.failed.set(false);
    const input = new SendPasswordResetCodeInput({ emailAddress: this.form.controls.emailAddress.value.trim() });
    this.accountService
      .sendPasswordResetCode(input)
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: () => {
          this.sent.set(true);
          this.startCooldown();
        },
        error: () => this.failed.set(true)
      });
  }

  private startCooldown(): void {
    this.stopCooldown();
    this.cooldown.set(RESEND_COOLDOWN_SECONDS);
    this.cooldownTimer = setInterval(() => {
      this.cooldown.update((s) => s - 1);
      if (this.cooldown() <= 0) {
        this.stopCooldown();
      }
    }, 1000);
  }

  private stopCooldown(): void {
    if (this.cooldownTimer) {
      clearInterval(this.cooldownTimer);
      this.cooldownTimer = null;
    }
  }

  // Validadores con el mensaje del handoff (vm-form-field muestra el texto si el error es un string)
  private emailRequired(control: AbstractControl): ValidationErrors | null {
    return String(control.value ?? '').trim() ? null : { emailRequired: this.l('EmailRequired') };
  }

  private emailFormat(control: AbstractControl): ValidationErrors | null {
    const value = String(control.value ?? '').trim();
    return !value || EMAIL_PATTERN.test(value) ? null : { emailInvalid: this.l('EmailInvalid') };
  }
}
