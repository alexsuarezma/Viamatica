import { ChangeDetectorRef, Directive, computed, inject, signal } from '@angular/core';
import { ControlValueAccessor } from '@angular/forms';
import { VM_FIELD_CONTEXT } from './vm-field-context';

/**
 * Base de los controles `vm-input`, `vm-select`, `vm-date` y `vm-switch`.
 * Zoneless: `writeValue` y `setDisabledState` llaman a `markForCheck()` porque Angular los invoca
 * fuera del ciclo de la plantilla del componente.
 */
@Directive()
export abstract class VmValueAccessor<T> implements ControlValueAccessor {
  protected readonly cd = inject(ChangeDetectorRef);
  private readonly field = inject(VM_FIELD_CONTEXT, { optional: true });

  readonly value = signal<T | null>(null);
  readonly disabled = signal(false);

  /** `aria-invalid` ("true" o ausente) según el error mostrado por el `vm-form-field` contenedor. */
  readonly ariaInvalid = computed(() => (this.field?.hasError() ? 'true' : null));
  /** `aria-describedby` apuntando al mensaje de error del `vm-form-field` contenedor. */
  readonly ariaDescribedBy = computed(() => (this.field?.hasError() ? this.field.errorId() : null));

  private onChange: (value: T | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: T | null): void {
    this.value.set(value ?? null);
    this.cd.markForCheck();
  }

  registerOnChange(fn: (value: T | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.disabled.set(isDisabled);
    this.cd.markForCheck();
  }

  /** Actualiza el valor desde la UI y avisa al formulario. */
  protected emit(value: T | null): void {
    this.value.set(value);
    this.onChange(value);
  }

  protected touch(): void {
    this.onTouched();
  }
}
