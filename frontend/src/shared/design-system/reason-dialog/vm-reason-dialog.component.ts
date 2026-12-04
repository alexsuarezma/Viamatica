import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { Subject } from 'rxjs';
import { VmLocalizer } from '../core/vm-localizer';
import { VmFormFieldComponent } from '../form-field/vm-form-field.component';
import { VmModalFooterComponent } from '../modal/vm-modal-footer.component';
import { VmModalHeaderComponent } from '../modal/vm-modal-header.component';

/** Opciones de `VmReasonDialogService.open` (textos ya localizados). */
export interface VmReasonDialogOptions {
  title: string;
  subtitle?: string;
  /** Etiqueta del campo (por defecto "Motivo"). */
  label?: string;
  /** Texto bajo el campo (p. ej. "el número no se libera"). */
  hint?: string;
  confirmLabel?: string;
  /** El motivo es obligatorio (por defecto sí). */
  required?: boolean;
  /** Largo máximo (por defecto 250). */
  maxLength?: number;
  /** Botón de confirmar en rojo. */
  danger?: boolean;
  icon?: string;
}

/**
 * Modal con un motivo (textarea). Se abre con `VmReasonDialogService`; el resultado sale por `result`
 * (texto recortado) o `null` si se cancela.
 */
@Component({
  selector: 'vm-reason-dialog',
  standalone: true,
  imports: [ReactiveFormsModule, VmModalHeaderComponent, VmModalFooterComponent, VmFormFieldComponent],
  templateUrl: './vm-reason-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmReasonDialogComponent implements OnInit {
  readonly i18n = inject(VmLocalizer);
  readonly modalRef = inject(BsModalRef);

  /** Lo asigna `initialState`. */
  options: VmReasonDialogOptions = { title: '' };

  readonly result = new Subject<string | null>();
  readonly reason = new FormControl('', { nonNullable: true });
  readonly group = new FormGroup({ reason: this.reason });
  readonly length = signal(0);
  maxLength = 250;
  private done = false;

  ngOnInit(): void {
    this.maxLength = this.options.maxLength ?? 250;
    const required = this.options.required ?? true;
    // Un solo mensaje ("Escribe el motivo (máx. 250 caracteres).") para vacío y para exceso de largo.
    const message = this.i18n.l('AnnulReasonRequired');
    this.reason.setValidators((c) => {
      const text = String(c.value ?? '').trim();
      return (required && !text) || text.length > this.maxLength ? { reasonInvalid: message } : null;
    });
    this.reason.updateValueAndValidity();
    this.reason.valueChanges.subscribe((v) => this.length.set(v.length));
    this.modalRef.onHidden?.subscribe(() => this.finish(null));
  }

  submit(): void {
    this.reason.markAsTouched();
    if (this.reason.invalid) {
      return;
    }
    this.finish(this.reason.value.trim());
    this.modalRef.hide();
  }

  cancel(): void {
    this.finish(null);
    this.modalRef.hide();
  }

  private finish(value: string | null): void {
    if (this.done) {
      return;
    }
    this.done = true;
    this.result.next(value);
    this.result.complete();
  }
}
