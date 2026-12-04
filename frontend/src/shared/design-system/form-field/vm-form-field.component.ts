import { ChangeDetectionStrategy, Component, computed, effect, forwardRef, inject, input, signal } from '@angular/core';
import { AbstractControl, ValidationErrors } from '@angular/forms';
import { VM_FIELD_CONTEXT, VmFieldContext } from '../core/vm-field-context';
import { VmLocalizer } from '../core/vm-localizer';

/** Código de error del validador → [clave de localización, propiedad del error usada como argumento `{0}`]. */
const ERROR_KEYS: Record<string, [string, string?]> = {
  required: ['ThisFieldIsRequired'],
  minlength: ['PleaseEnterAtLeastNCharacter', 'requiredLength'],
  maxlength: ['PleaseEnterNoMoreThanNCharacter', 'requiredLength'],
  email: ['InvalidEmailAddress'],
  pattern: ['InvalidPattern'],
  userName: ['UserNameRulesMessage'],
  password: ['PasswordRulesMessage'],
  identification: ['InvalidIdentification'],
  mobilePhone: ['InvalidMobilePhone'],
  minAge: ['MinAgeRequired', 'requiredAge'],
  notEqualTo: ['ValuesMustBeDifferent'],
  matchField: ['PairsDoNotMatch']
};

/**
 * Etiqueta + control + ayuda + primer error localizado.
 * El control proyectado (`vm-input`, `vm-select`, …) va dentro; se le pasa el `FormControl` en `[control]`
 * para mostrar el error cuando esté tocado o modificado.
 */
@Component({
  selector: 'vm-form-field',
  standalone: true,
  templateUrl: './vm-form-field.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: VM_FIELD_CONTEXT, useExisting: forwardRef(() => VmFormFieldComponent) }]
})
export class VmFormFieldComponent implements VmFieldContext {
  private static nextId = 0;
  private readonly uid = `vm-field-${VmFormFieldComponent.nextId++}`;

  private readonly i18n = inject(VmLocalizer);

  /** Etiqueta (clave de localización o texto). */
  readonly label = input<string>('');
  readonly required = input(false);
  readonly hint = input<string>('');
  readonly control = input<AbstractControl | null>(null);
  /** `id` del control proyectado (enlaza `label[for]`). */
  readonly forId = input<string>('');

  // Se incrementa con cada evento del control para recalcular el error (zoneless: las signals notifican a OnPush)
  private readonly version = signal(0);

  readonly errorMessage = computed(() => {
    this.version();
    const control = this.control();
    if (!control || !control.errors || !(control.touched || control.dirty)) {
      return '';
    }
    return this.firstError(control.errors);
  });

  readonly hasError = computed(() => !!this.errorMessage());
  readonly errorId = computed(() => `${this.forId() || this.uid}-error`);

  readonly labelText = computed(() => (this.label() ? this.i18n.l(this.label()) : ''));

  constructor() {
    effect((onCleanup) => {
      const control = this.control();
      if (!control) {
        return;
      }
      const sub = control.events.subscribe(() => this.version.update((v) => v + 1));
      onCleanup(() => sub.unsubscribe());
    });
  }

  private firstError(errors: ValidationErrors): string {
    const code = 'required' in errors ? 'required' : Object.keys(errors)[0];
    const mapping = ERROR_KEYS[code];
    if (!mapping) {
      return typeof errors[code] === 'string' ? (errors[code] as string) : this.i18n.l('InvalidPattern');
    }
    const [key, argProperty] = mapping;
    const detail = errors[code];
    const arg = argProperty && detail && typeof detail === 'object' ? detail[argProperty] : undefined;
    return arg !== undefined && arg !== null ? this.i18n.l(key, arg) : this.i18n.l(key);
  }
}
