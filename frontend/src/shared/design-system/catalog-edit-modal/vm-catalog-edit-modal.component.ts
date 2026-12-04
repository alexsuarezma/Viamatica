import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { VmLocalizer } from '../core/vm-localizer';
import { VmFormFieldComponent } from '../form-field/vm-form-field.component';
import { VmInputComponent } from '../input/vm-input.component';
import { VmBusyDirective } from '../loading/vm-busy.directive';
import { VmModalFooterComponent } from '../modal/vm-modal-footer.component';
import { VmModalHeaderComponent } from '../modal/vm-modal-header.component';
import { VmNotifyService } from '../services/vm-notify.service';
import { VmSwitchComponent } from '../switch/vm-switch.component';
import {
  CATALOG_CODE_PATTERN,
  VmCatalogConfig,
  VmCatalogEditState,
  VmCatalogItem,
  VmCatalogKey
} from '../catalog-page/vm-catalog-page.models';

/** Modal pequeño de alta/edición de un registro de catálogo (`vm-catalog-page`). */
@Component({
  selector: 'vm-catalog-edit-modal',
  standalone: true,
  imports: [ReactiveFormsModule, VmBusyDirective, VmFormFieldComponent, VmInputComponent, VmModalFooterComponent, VmModalHeaderComponent, VmSwitchComponent],
  templateUrl: './vm-catalog-edit-modal.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmCatalogEditModalComponent implements OnInit, VmCatalogEditState {
  readonly i18n = inject(VmLocalizer);
  readonly bsModalRef = inject(BsModalRef);
  private readonly notify = inject(VmNotifyService);
  private readonly destroyRef = inject(DestroyRef);

  /** Por `initialState`. */
  config?: VmCatalogConfig;
  /** Registro a editar; vacío = alta. */
  itemId?: VmCatalogKey | null;

  readonly saved = output<VmCatalogItem>();

  readonly loading = signal(false);
  readonly saving = signal(false);
  /** Código mostrado en edición (no se modifica). */
  readonly currentCode = signal('');

  readonly form = new FormGroup({
    code: new FormControl('', { nonNullable: true, validators: [(c) => this.codeValidator(c)] }),
    description: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    isActive: new FormControl(true, { nonNullable: true })
  });

  get isEdit(): boolean {
    return this.itemId !== null && this.itemId !== undefined;
  }

  /** El código se pide sólo en altas de catálogos con código. */
  get showCodeInput(): boolean {
    return !this.isEdit && this.hasCodeField;
  }

  get hasCodeField(): boolean {
    return this.config?.keyType === 'text3' || !!this.config?.hasCode;
  }

  ngOnInit(): void {
    const config = this.config;
    if (!config) {
      return;
    }
    this.form.controls.description.addValidators(Validators.maxLength(config.descriptionMaxLength));
    if (!this.showCodeInput) {
      this.form.controls.code.disable({ emitEvent: false });
    }

    // Código siempre en mayúsculas
    this.form.controls.code.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((value) => {
      const upper = (value ?? '').toUpperCase();
      if (upper !== value) {
        this.form.controls.code.setValue(upper, { emitEvent: false });
      }
    });

    if (this.isEdit) {
      this.loading.set(true);
      config.dataSource
        .getForEdit(this.itemId as VmCatalogKey)
        .pipe(finalize(() => this.loading.set(false)))
        .subscribe({
          next: (item) => {
            this.currentCode.set(config.keyType === 'text3' ? String(item.id) : item.code ?? '');
            this.form.patchValue({ description: item.description, isActive: item.isActive });
          },
          error: () => this.bsModalRef.hide()
        });
    }
  }

  save(): void {
    const config = this.config;
    if (!config) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const code = this.showCodeInput ? value.code : undefined;
    this.saving.set(true);
    config.dataSource
      .createOrEdit({
        id: this.isEdit ? (this.itemId as VmCatalogKey) : config.keyType === 'text3' ? code ?? null : null,
        isNew: !this.isEdit,
        description: value.description.trim(),
        isActive: config.hasActive ? value.isActive : true,
        code: config.hasCode ? code : undefined
      })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((item) => {
        this.notify.success(this.isEdit ? this.i18n.l('SavedSuccessfully') : this.i18n.l('Catalog.Created', item.description));
        this.bsModalRef.hide();
        this.saved.emit(item);
      });
  }

  private codeValidator(control: AbstractControl): ValidationErrors | null {
    return CATALOG_CODE_PATTERN.test(String(control.value ?? '')) ? null : { catalogCode: this.i18n.l('CatalogCodeInvalid') };
  }
}
