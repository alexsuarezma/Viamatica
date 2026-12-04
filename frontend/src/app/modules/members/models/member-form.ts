import { AbstractControl, FormControl, FormGroup, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { VmValidators } from '@shared/design-system';
import { CreateOrEditMemberDto, MemberDto } from '@shared/service-proxies/service-proxies';

/** Largos del agregado `Member` (espejo de `MemberConsts` y de los VO del backend). */
export const MEMBER_LIMITS = {
  nameMax: 50,
  emailMax: 120,
  addressMin: 15,
  addressMax: 120,
  emergencyNameMax: 100,
  identificationMax: 13
} as const;

export interface MemberFormControls {
  identification: FormControl<string>;
  firstName: FormControl<string>;
  lastName: FormControl<string>;
  birthDate: FormControl<string>;
  email: FormControl<string>;
  phone: FormControl<string>;
  address: FormControl<string>;
  emergencyContactName: FormControl<string>;
  emergencyContactPhone: FormControl<string>;
}

export type MemberForm = FormGroup<MemberFormControls>;

/** Largo entre `min` y `max` tras `Trim()` (regla de la dirección). Reusa los mensajes de minlength/maxlength. */
export function trimmedLength(min: number, max: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = String(control.value ?? '').trim();
    if (!value) {
      return null;
    }
    if (value.length < min) {
      return { minlength: { requiredLength: min, actualLength: value.length } };
    }
    return value.length > max ? { maxlength: { requiredLength: max, actualLength: value.length } } : null;
  };
}

/** Texto obligatorio que no sea sólo espacios. */
const requiredText: ValidatorFn = (control) => (String(control.value ?? '').trim() ? null : { required: true });

/** Formulario del socio compartido por Socios (F4-08) y Atención al socio (F4-07). */
export function buildMemberForm(): MemberForm {
  const text = (validators: ValidatorFn[] = []) => new FormControl('', { nonNullable: true, validators: [requiredText, ...validators] });
  return new FormGroup<MemberFormControls>({
    identification: text([VmValidators.identification()]),
    firstName: text([Validators.maxLength(MEMBER_LIMITS.nameMax)]),
    lastName: text([Validators.maxLength(MEMBER_LIMITS.nameMax)]),
    birthDate: text([VmValidators.minAge()]),
    email: text([Validators.email, Validators.maxLength(MEMBER_LIMITS.emailMax)]),
    phone: text([VmValidators.mobilePhone()]),
    address: text([trimmedLength(MEMBER_LIMITS.addressMin, MEMBER_LIMITS.addressMax)]),
    emergencyContactName: text([Validators.maxLength(MEMBER_LIMITS.emergencyNameMax)]),
    emergencyContactPhone: text([VmValidators.mobilePhone(), VmValidators.notEqualTo('phone')])
  });
}

/** Carga un socio existente; la identificación queda de sólo lectura (S-36). */
export function patchMemberForm(form: MemberForm, member: CreateOrEditMemberDto | MemberDto): void {
  form.reset({
    identification: member.identification ?? '',
    firstName: member.firstName ?? '',
    lastName: member.lastName ?? '',
    birthDate: member.birthDate ?? '',
    email: member.email ?? '',
    phone: member.phone ?? '',
    address: member.address ?? '',
    emergencyContactName: member.emergencyContactName ?? '',
    emergencyContactPhone: member.emergencyContactPhone ?? ''
  });
}

export function memberFormToDto(form: MemberForm, id?: number | null): CreateOrEditMemberDto {
  const v = form.getRawValue();
  return new CreateOrEditMemberDto({
    id: id ?? undefined,
    identification: v.identification.trim(),
    firstName: v.firstName.trim(),
    lastName: v.lastName.trim(),
    birthDate: v.birthDate,
    email: v.email.trim(),
    phone: v.phone.trim(),
    address: v.address.trim(),
    emergencyContactName: v.emergencyContactName.trim(),
    emergencyContactPhone: v.emergencyContactPhone.trim()
  });
}
