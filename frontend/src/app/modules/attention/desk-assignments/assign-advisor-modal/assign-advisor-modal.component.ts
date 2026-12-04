import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmOption } from '@shared/design-system';
import { AdvisorLookupDto, AssignAdvisorInput, DeskAssignmentDto, DeskAssignmentServiceProxy } from '@shared/service-proxies/service-proxies';

/**
 * Asigna un asesor disponible (ACT y sin punto) a un punto. `deskId`, `deskName` y `advisors` llegan por `initialState`.
 * Si el servidor rechaza la asignación, el interceptor de ABP muestra el error y se emite `failed` para recargar el tablero.
 */
@Component({
  selector: 'app-assign-advisor-modal',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './assign-advisor-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AssignAdvisorModalComponent extends AppComponentBase implements OnInit {
  readonly bsModalRef = inject(BsModalRef);
  private readonly proxy = inject(DeskAssignmentServiceProxy);

  deskId = 0;
  deskName = '';
  advisors: AdvisorLookupDto[] = [];

  readonly saved = output<DeskAssignmentDto>();
  readonly failed = output<void>();

  readonly saving = signal(false);
  readonly options = signal<VmOption[]>([]);

  readonly form = new FormGroup({
    userId: new FormControl<number | null>(null, Validators.required)
  });

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.options.set(
      this.advisors.map((a) => ({ value: a.userId, label: a.fullName ? `${a.fullName} (${a.userName})` : (a.userName ?? '') }))
    );
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const userId = this.form.controls.userId.value as number;
    const advisor = this.advisors.find((a) => a.userId === userId);
    this.saving.set(true);
    this.proxy
      .assign(new AssignAdvisorInput({ deskId: this.deskId, userId }))
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: (result) => {
          this.notify.success(this.l('DeskAssignments.Assigned', advisor?.fullName || advisor?.userName, this.deskName));
          this.saved.emit(result);
          this.bsModalRef.hide();
        },
        error: () => this.failed.emit()
      });
  }
}
