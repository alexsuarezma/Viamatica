import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { PASSWORD_PATTERN, USER_NAME_PATTERN } from '@shared/helpers/user-validation';

/** `^\d{10,13}$`: espejo del VO `Identification` del backend. */
export const IDENTIFICATION_PATTERN = '^\\d{10,13}$';
/** `^09\d{8}$`: espejo del VO `MobilePhone` del backend. */
export const MOBILE_PHONE_PATTERN = '^09\\d{8}$';
/** Edad mínima para inscribirse como socio. */
export const MEMBER_MIN_AGE = 16;

const isEmpty = (value: unknown): boolean => value === null || value === undefined || value === '';

function patternValidator(pattern: string, errorKey: string): ValidatorFn {
  const regex = new RegExp(pattern);
  return (control: AbstractControl): ValidationErrors | null =>
    isEmpty(control.value) || regex.test(String(control.value)) ? null : { [errorKey]: true };
}

/** Convierte `yyyy-MM-dd` o `Date` a fecha local sin desfase de zona horaria. */
function toDate(value: unknown): Date | null {
  if (value instanceof Date) {
    return isNaN(value.getTime()) ? null : value;
  }
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(String(value));
  if (!match) {
    return null;
  }
  return new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]));
}

/** Años cumplidos de `birth` a la fecha `on`. */
export function yearsBetween(birth: Date, on: Date): number {
  let years = on.getFullYear() - birth.getFullYear();
  const beforeBirthday =
    on.getMonth() < birth.getMonth() || (on.getMonth() === birth.getMonth() && on.getDate() < birth.getDate());
  if (beforeBirthday) {
    years--;
  }
  return years;
}

// Controles ya enlazados a su campo "otro" (para revalidar cuando éste cambia)
const linked = new WeakSet<AbstractControl>();

function linkToSibling(control: AbstractControl, other: AbstractControl): void {
  if (linked.has(control)) {
    return;
  }
  linked.add(control);
  let revalidating = false; // evita bucles si ambos campos se enlazan entre sí
  other.valueChanges.subscribe(() => {
    if (revalidating) {
      return;
    }
    revalidating = true;
    control.updateValueAndValidity({ onlySelf: true });
    revalidating = false;
  });
}

/**
 * Validadores reactivos del design system. Los códigos de error (`userName`, `password`, …) los traduce
 * `vm-form-field` a mensajes localizados. Cada uno devuelve `null` si el valor está vacío (usar `Validators.required`).
 */
export const VmValidators = {
  /** Nombre de usuario (reglas de `UserValidationRules`). Error: `userName`. */
  userName: (): ValidatorFn => patternValidator(USER_NAME_PATTERN, 'userName'),

  /** Contraseña (reglas de `UserValidationRules`). Error: `password`. */
  password: (): ValidatorFn => patternValidator(PASSWORD_PATTERN, 'password'),

  /** Identificación de 10 a 13 dígitos. Error: `identification`. */
  identification: (): ValidatorFn => patternValidator(IDENTIFICATION_PATTERN, 'identification'),

  /** Celular ecuatoriano `09XXXXXXXX`. Error: `mobilePhone`. */
  mobilePhone: (): ValidatorFn => patternValidator(MOBILE_PHONE_PATTERN, 'mobilePhone'),

  /**
   * Edad mínima a la fecha actual (o a `today`). Acepta `yyyy-MM-dd` o `Date`.
   * Error: `minAge: { requiredAge, actualAge }`.
   */
  minAge:
    (age: number = MEMBER_MIN_AGE, today: () => Date = () => new Date()): ValidatorFn =>
    (control: AbstractControl): ValidationErrors | null => {
      if (isEmpty(control.value)) {
        return null;
      }
      const birth = toDate(control.value);
      if (!birth) {
        return { minAge: { requiredAge: age, actualAge: null } };
      }
      const actual = yearsBetween(birth, today());
      return actual >= age ? null : { minAge: { requiredAge: age, actualAge: actual } };
    },

  /** El valor debe ser distinto al del campo hermano `otherField`. Error: `notEqualTo`. */
  notEqualTo:
    (otherField: string): ValidatorFn =>
    (control: AbstractControl): ValidationErrors | null => {
      const other = control.parent?.get(otherField);
      if (!other) {
        return null;
      }
      linkToSibling(control, other);
      return isEmpty(control.value) || control.value !== other.value ? null : { notEqualTo: { otherField } };
    },

  /** El valor debe coincidir con el del campo hermano `otherField` (confirmar contraseña). Error: `matchField`. */
  matchField:
    (otherField: string): ValidatorFn =>
    (control: AbstractControl): ValidationErrors | null => {
      const other = control.parent?.get(otherField);
      if (!other) {
        return null;
      }
      linkToSibling(control, other);
      return control.value === other.value ? null : { matchField: { otherField } };
    }
};
