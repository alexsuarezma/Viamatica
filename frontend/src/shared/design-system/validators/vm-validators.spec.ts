import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { VmValidators, yearsBetween } from './vm-validators';

describe('VmValidators', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideExperimentalZonelessChangeDetection()] });
  });

  const errorsOf = (validator: ReturnType<typeof VmValidators.userName>, value: unknown) =>
    validator(new FormControl(value));

  it('ignora valores vacíos (los cubre Validators.required)', () => {
    expect(errorsOf(VmValidators.userName(), '')).toBeNull();
    expect(errorsOf(VmValidators.identification(), null)).toBeNull();
    expect(errorsOf(VmValidators.mobilePhone(), undefined)).toBeNull();
  });

  it('userName', () => {
    expect(errorsOf(VmValidators.userName(), 'administrador01')).toBeNull();
    expect(errorsOf(VmValidators.userName(), 'corto1')).toEqual({ userName: true });
    expect(errorsOf(VmValidators.userName(), '1administrador01')).toEqual({ userName: true });
    expect(errorsOf(VmValidators.userName(), 'administrador_01')).toEqual({ userName: true });
  });

  it('password', () => {
    expect(errorsOf(VmValidators.password(), 'Abcdef123!x')).toBeNull();
    expect(errorsOf(VmValidators.password(), 'abcdef123!x')).toEqual({ password: true });
    expect(errorsOf(VmValidators.password(), 'Ab1!')).toEqual({ password: true });
  });

  it('identification: 10 a 13 dígitos', () => {
    expect(errorsOf(VmValidators.identification(), '1712345678')).toBeNull();
    expect(errorsOf(VmValidators.identification(), '1712345678001')).toBeNull();
    expect(errorsOf(VmValidators.identification(), '171234567')).toEqual({ identification: true });
    expect(errorsOf(VmValidators.identification(), '17123456789012')).toEqual({ identification: true });
    expect(errorsOf(VmValidators.identification(), '17123abc78')).toEqual({ identification: true });
  });

  it('mobilePhone: 09 + 8 dígitos', () => {
    expect(errorsOf(VmValidators.mobilePhone(), '0991234567')).toBeNull();
    expect(errorsOf(VmValidators.mobilePhone(), '0891234567')).toEqual({ mobilePhone: true });
    expect(errorsOf(VmValidators.mobilePhone(), '099123456')).toEqual({ mobilePhone: true });
  });

  describe('minAge', () => {
    const today = () => new Date(2026, 11, 4); // 2026-12-04

    it('acepta 16 años cumplidos hoy', () => {
      expect(errorsOf(VmValidators.minAge(16, today), '2010-12-04')).toBeNull();
    });

    it('rechaza a quien cumple 16 mañana', () => {
      expect(errorsOf(VmValidators.minAge(16, today), '2010-12-05')).toEqual({
        minAge: { requiredAge: 16, actualAge: 15 }
      });
    });

    it('rechaza fechas inválidas', () => {
      expect(errorsOf(VmValidators.minAge(16, today), 'no-es-fecha')).toEqual({
        minAge: { requiredAge: 16, actualAge: null }
      });
    });

    it('yearsBetween respeta el cumpleaños', () => {
      expect(yearsBetween(new Date(2000, 5, 15), new Date(2026, 5, 14))).toBe(25);
      expect(yearsBetween(new Date(2000, 5, 15), new Date(2026, 5, 15))).toBe(26);
    });
  });

  describe('campos hermanos', () => {
    const build = () =>
      new FormGroup({
        phone: new FormControl('0991234567'),
        emergency: new FormControl('', [VmValidators.notEqualTo('phone')]),
        password: new FormControl('Abcdef123!x'),
        confirm: new FormControl('', [VmValidators.matchField('password')])
      });

    it('notEqualTo falla si coincide con el otro campo', () => {
      const form = build();
      form.controls.emergency.setValue('0991234567');
      expect(form.controls.emergency.errors).toEqual({ notEqualTo: { otherField: 'phone' } });
      form.controls.emergency.setValue('0987654321');
      expect(form.controls.emergency.errors).toBeNull();
    });

    it('notEqualTo se revalida cuando cambia el otro campo', () => {
      const form = build();
      form.controls.emergency.setValue('0987654321');
      form.controls.phone.setValue('0987654321');
      expect(form.controls.emergency.errors).toEqual({ notEqualTo: { otherField: 'phone' } });
    });

    it('matchField', () => {
      const form = build();
      form.controls.confirm.setValue('otra');
      expect(form.controls.confirm.errors).toEqual({ matchField: { otherField: 'password' } });
      form.controls.confirm.setValue('Abcdef123!x');
      expect(form.controls.confirm.errors).toBeNull();
      form.controls.password.setValue('Nueva123!xyz');
      expect(form.controls.confirm.errors).toEqual({ matchField: { otherField: 'password' } });
    });

    it('sin grupo padre no valida', () => {
      expect(VmValidators.matchField('x')(new FormControl('a'))).toBeNull();
      expect(VmValidators.notEqualTo('x')(new FormControl('a'))).toBeNull();
    });
  });
});
