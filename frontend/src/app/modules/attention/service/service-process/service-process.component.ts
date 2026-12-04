import { ChangeDetectionStrategy, Component, Injector, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormControl, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import {
  VM_DESIGN_SYSTEM,
  VmOption,
  vmFormatBusinessDate,
  vmFormatInstant,
  vmFormatMoney
} from '@shared/design-system';
import {
  AttentionDto,
  CancelMembershipInput,
  ChangePaymentMethodInput,
  ChangePlanInput,
  CreatePaymentInput,
  EnrollInput,
  MembershipDto,
  MembershipServiceProxy,
  PaymentMethodServiceProxy,
  PaymentServiceProxy,
  PlanDto,
  PlanServiceProxy
} from '@shared/service-proxies/service-proxies';
import { orNull } from '../models/service-models';

/** Monto > 0 con hasta 2 decimales (espejo de `PaymentAmountInvalid`). */
function amountValidator(message: string): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (value === null || value === undefined || value === '') {
      return null;
    }
    const n = Number(value);
    return n > 0 && Math.abs(Math.round(n * 100) - n * 100) < 1e-6 ? null : { amount: message };
  };
}

/**
 * Panel del proceso en curso según el tipo de atención (INS, PAG, CPL, CFP, CAN). Se crea uno por atención
 * (el contenedor lo regenera con `@for ... track attention.id`) y emite `done` con el mensaje de resultado.
 */
@Component({
  selector: 'app-service-process',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './service-process.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ServiceProcessComponent extends AppComponentBase implements OnInit {
  private readonly plansProxy = inject(PlanServiceProxy);
  private readonly methodsProxy = inject(PaymentMethodServiceProxy);
  private readonly membershipsProxy = inject(MembershipServiceProxy);
  private readonly paymentsProxy = inject(PaymentServiceProxy);

  readonly attention = input.required<AttentionDto>();
  readonly memberName = input<string>('');

  readonly done = output<string>();
  /** Error de la API (el contenedor revisa si la sesión de punto se cerró). */
  readonly failed = output<unknown>();

  readonly type = computed(() => this.attention().attentionTypeId ?? '');
  readonly plans = signal<PlanDto[]>([]);
  readonly methods = signal<VmOption<number>[]>([]);
  readonly membership = signal<MembershipDto | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly result = signal<string | null>(null);

  readonly planId = new FormControl<number | null>(null, Validators.required);
  readonly paymentMethodId = new FormControl<number | null>(null, Validators.required);
  readonly amount = new FormControl<number | null>(null, [Validators.required, amountValidator(this.l('PaymentAmountInvalid'))]);
  readonly payMethodOptional = new FormControl<number | null>(null);
  readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(250)] });

  readonly selectedPlan = computed(() => this.plans().find((p) => p.id === this.planValue()) ?? null);
  readonly otherPlans = computed(() => this.plans().filter((p) => p.id !== this.membership()?.planId));
  readonly otherMethods = computed(() => this.methods().filter((m) => m.value !== this.membership()?.paymentMethodId));
  readonly needsMembership = computed(() => this.type() !== 'INS');
  readonly today = vmFormatInstant(new Date(), 'date');
  private readonly planValue = signal<number | null>(null);

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    const type = this.type();
    let pending = 0;
    const track = <T>(obs: Observable<T>, next: (v: T) => void) => {
      pending++;
      obs.pipe(finalize(() => --pending === 0 && this.loading.set(false))).subscribe({ next, error: (e) => this.failed.emit(e) });
    };
    if (type === 'INS' || type === 'CPL') {
      track(this.plansProxy.getLookup(), (r) => this.plans.set(r.items ?? []));
    }
    if (type === 'INS' || type === 'PAG' || type === 'CFP') {
      track(this.methodsProxy.getLookup(), (r) => this.methods.set((r.items ?? []).map((m) => ({ value: m.id, label: m.displayName ?? '' }))));
    }
    if (this.needsMembership()) {
      track(this.membershipsProxy.getCurrentByMember(this.attention().memberId), (m) => this.setMembership(orNull(m)));
    }
    if (pending === 0) {
      this.loading.set(false);
    }
  }

  selectPlan(id: number): void {
    this.planId.setValue(id);
    this.planId.markAsTouched();
    this.planValue.set(id);
  }

  planMeta(plan: PlanDto): string {
    return vmFormatMoney(plan.price);
  }

  planDescription(plan: PlanDto): string {
    return this.l('Service.PlanDuration', plan.durationMonths);
  }

  submit(): void {
    switch (this.type()) {
      case 'INS':
        return this.enroll();
      case 'PAG':
        return this.pay();
      case 'CPL':
        return this.changePlan();
      case 'CFP':
        return this.changeMethod();
      case 'CAN':
        return this.cancel();
    }
  }

  private enroll(): void {
    this.planId.markAsTouched();
    this.paymentMethodId.markAsTouched();
    if (this.planId.invalid || this.paymentMethodId.invalid) {
      return;
    }
    const plan = this.selectedPlan();
    this.run(
      this.membershipsProxy.enroll(
        new EnrollInput({ memberId: this.attention().memberId, member: undefined, planId: this.planId.value!, paymentMethodId: this.paymentMethodId.value! })
      ),
      (out) => {
        this.setMembership(out.membership);
        return this.l('Service.Enrolled', vmFormatBusinessDate(out.membership?.endDate), vmFormatMoney(plan?.price));
      }
    );
  }

  private pay(): void {
    this.amount.markAsTouched();
    if (this.amount.invalid) {
      return;
    }
    this.run(
      this.paymentsProxy.create(
        new CreatePaymentInput({
          memberId: this.attention().memberId!,
          amount: Number(this.amount.value),
          paymentMethodId: this.payMethodOptional.value ?? undefined
        })
      ),
      (p) => this.l('Service.PaymentRegistered', vmFormatMoney(p.amount), p.paymentMethodDescription ?? '')
    );
  }

  private changePlan(): void {
    this.planId.markAsTouched();
    const membership = this.membership();
    if (this.planId.invalid || !membership) {
      return;
    }
    this.run(this.membershipsProxy.changePlan(new ChangePlanInput({ membershipId: membership.id, newPlanId: this.planId.value! })), (m) => {
      this.setMembership(m);
      return this.l('Service.ProcessDone', this.attention().attentionTypeDescription, this.memberName());
    });
  }

  private changeMethod(): void {
    this.paymentMethodId.markAsTouched();
    const membership = this.membership();
    if (this.paymentMethodId.invalid || !membership) {
      return;
    }
    this.run(
      this.membershipsProxy.changePaymentMethod(new ChangePaymentMethodInput({ membershipId: membership.id, paymentMethodId: this.paymentMethodId.value! })),
      (m) => {
        this.setMembership(m);
        return this.l('Service.ProcessDone', this.attention().attentionTypeDescription, this.memberName());
      }
    );
  }

  private cancel(): void {
    const membership = this.membership();
    if (this.reason.invalid || !membership) {
      return;
    }
    this.run(
      this.membershipsProxy.cancel(new CancelMembershipInput({ membershipId: membership.id, reason: this.reason.value.trim() || undefined })),
      (m) => {
        this.setMembership(m);
        return this.l('Service.ProcessDone', this.attention().attentionTypeDescription, this.memberName());
      }
    );
  }

  private run<T>(request: Observable<T>, message: (value: T) => string): void {
    this.saving.set(true);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (value) => {
        const text = message(value);
        this.result.set(text);
        this.notify.success(text);
        this.done.emit(text);
      },
      error: (e) => this.failed.emit(e)
    });
  }

  private setMembership(m: MembershipDto | null): void {
    this.membership.set(m);
    if (m && this.type() === 'PAG' && this.payMethodOptional.value === null) {
      this.payMethodOptional.setValue(m.paymentMethodId);
    }
  }
}
