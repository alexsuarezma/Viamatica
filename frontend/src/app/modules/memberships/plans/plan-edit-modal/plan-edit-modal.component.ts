import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormArray, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmNotifyService } from '@shared/design-system';
import { CreateOrEditPlanDto, PlanBenefitInput, PlanDto, PlanServiceProxy } from '@shared/service-proxies/service-proxies';
import { PLAN_LIMITS, PLAN_PRICE_PATTERN, PlanEditModalState } from '../../models/plan.models';

type BenefitGroup = FormGroup<{ id: FormControl<number | null>; name: FormControl<string> }>;

/** Alta/edición de un plan con su lista de beneficios (los quitados se eliminan lógicamente en el servidor). */
@Component({
  selector: 'app-plan-edit-modal',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './plan-edit-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class PlanEditModalComponent extends AppComponentBase implements OnInit, PlanEditModalState {
  private readonly planService = inject(PlanServiceProxy);
  private readonly notifyService = inject(VmNotifyService);
  readonly bsModalRef = inject(BsModalRef);

  /** Id del plan a editar (por `initialState`); vacío = nuevo. */
  planId?: number;

  readonly saved = output<PlanDto>();

  readonly limits = PLAN_LIMITS;
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(PLAN_LIMITS.nameMaxLength)] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(PLAN_LIMITS.descriptionMaxLength)] }),
    durationMonths: new FormControl<number | null>(null, { validators: [(c) => this.durationValidator(c)] }),
    price: new FormControl<number | null>(null, { validators: [(c) => this.priceValidator(c)] }),
    isActive: new FormControl(true, { nonNullable: true }),
    benefits: new FormArray<BenefitGroup>([])
  });

  readonly description = toSignal(this.form.controls.description.valueChanges, { initialValue: '' });

  constructor(injector: Injector) {
    super(injector);
  }

  get benefits(): FormArray<BenefitGroup> {
    return this.form.controls.benefits;
  }

  get isEdit(): boolean {
    return !!this.planId;
  }

  ngOnInit(): void {
    if (!this.planId) {
      return;
    }
    this.loading.set(true);
    this.planService
      .getForEdit(this.planId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (plan) => {
          this.form.patchValue({
            name: plan.name ?? '',
            description: plan.description ?? '',
            durationMonths: plan.durationMonths,
            price: plan.price,
            isActive: plan.isActive
          });
          (plan.benefits ?? []).forEach((b) => this.benefits.push(this.createBenefit(b.id ?? null, b.name ?? '')));
        },
        error: () => this.bsModalRef.hide()
      });
  }

  addBenefit(): void {
    this.benefits.push(this.createBenefit(null, ''));
  }

  removeBenefit(index: number): void {
    this.benefits.removeAt(index);
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const input = new CreateOrEditPlanDto({
      id: this.planId,
      name: value.name.trim(),
      description: value.description.trim() || undefined,
      durationMonths: value.durationMonths ?? 0,
      price: value.price ?? 0,
      isActive: value.isActive,
      benefits: value.benefits.map((b) => new PlanBenefitInput({ id: b.id ?? undefined, name: b.name.trim() }))
    });

    this.saving.set(true);
    this.planService
      .createOrEdit(input)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((plan) => {
        this.notifyService.success(this.l('Plans.Saved', plan.name, plan.benefits?.length ?? 0));
        this.bsModalRef.hide();
        this.saved.emit(plan);
      });
  }

  private createBenefit(id: number | null, name: string): BenefitGroup {
    return new FormGroup({
      id: new FormControl<number | null>(id),
      name: new FormControl(name, { nonNullable: true, validators: [(c) => this.benefitValidator(c)] })
    });
  }

  // Validadores con el mensaje de negocio del handoff (vm-form-field muestra el texto si el error es un string)
  private durationValidator(control: AbstractControl): ValidationErrors | null {
    const value = control.value as number | null;
    const valid =
      value !== null &&
      Number.isInteger(value) &&
      value >= PLAN_LIMITS.minDurationMonths &&
      value <= PLAN_LIMITS.maxDurationMonths;
    return valid ? null : { planData: this.l('PlanDataInvalid') };
  }

  private priceValidator(control: AbstractControl): ValidationErrors | null {
    const value = control.value as number | null;
    const valid = value !== null && value > 0 && PLAN_PRICE_PATTERN.test(String(value));
    return valid ? null : { planData: this.l('PlanDataInvalid') };
  }

  private benefitValidator(control: AbstractControl): ValidationErrors | null {
    const value = String(control.value ?? '').trim();
    return value && value.length <= PLAN_LIMITS.benefitNameMaxLength ? null : { benefitName: this.l('BenefitNameRequired') };
  }
}
