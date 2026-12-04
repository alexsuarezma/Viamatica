import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM } from '@shared/design-system';
import { CreateOrEditFrontDeskDto, FrontDeskDto, FrontDeskServiceProxy } from '@shared/service-proxies/service-proxies';
import { FRONT_DESK_NAME_MAX } from '../models/front-desk.constants';

/** Alta y edición de un punto de atención. `deskId` llega por `initialState` (`null` = alta). */
@Component({
  selector: 'app-front-desk-form-modal',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './front-desk-form-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FrontDeskFormModalComponent extends AppComponentBase implements OnInit {
  readonly bsModalRef = inject(BsModalRef);
  private readonly proxy = inject(FrontDeskServiceProxy);

  deskId: number | null = null;

  readonly saved = output<FrontDeskDto>();

  readonly nameMax = FRONT_DESK_NAME_MAX;
  readonly loading = signal(false);
  readonly saving = signal(false);

  readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(FRONT_DESK_NAME_MAX)] }),
    isActive: new FormControl(true, { nonNullable: true })
  });

  constructor(injector: Injector) {
    super(injector);
  }

  get isEdit(): boolean {
    return this.deskId !== null;
  }

  ngOnInit(): void {
    if (this.deskId === null) {
      return;
    }
    this.loading.set(true);
    this.proxy
      .getForEdit(this.deskId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe((result) => this.form.patchValue({ name: result.name, isActive: result.isActive }));
  }

  save(): void {
    const name = this.form.controls.name.value.trim();
    if (!name) {
      this.form.controls.name.setValue('');
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.proxy
      .createOrEdit(new CreateOrEditFrontDeskDto({ id: this.deskId ?? undefined, name, isActive: this.form.controls.isActive.value }))
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((result) => {
        this.notify.success(this.isEdit ? this.l('SavedSuccessfully') : this.l('FrontDesks.Created', result.name));
        this.saved.emit(result);
        this.bsModalRef.hide();
      });
  }
}
