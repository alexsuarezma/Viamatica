import { TestBed } from '@angular/core/testing';
import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import {
  PASSWORD_PATTERN,
  USER_NAME_PATTERN,
  evaluatePasswordRequirements,
  generatePassword
} from './user-validation';

describe('user-validation', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideExperimentalZonelessChangeDetection()] });
  });

  const userRe = new RegExp(USER_NAME_PATTERN);
  const passRe = new RegExp(PASSWORD_PATTERN);

  it('acepta nombres de usuario validos', () => {
    expect(userRe.test('administrador01')).toBeTrue();
    expect(userRe.test('asesor.ventas12')).toBeTrue();
  });

  it('rechaza nombres de usuario invalidos', () => {
    expect(userRe.test('1administrador')).toBeFalse(); // no inicia con letra
    expect(userRe.test('administrador')).toBeFalse(); // sin numeros
    expect(userRe.test('administrad1')).toBeFalse(); // un solo numero
    expect(userRe.test('admin_istrador01')).toBeFalse(); // caracter especial no permitido
    expect(userRe.test('admin01')).toBeFalse(); // muy corto
  });

  it('acepta y rechaza contrasenas segun el patron', () => {
    expect(passRe.test('Abcdefgh1!')).toBeTrue();
    expect(passRe.test('abcdefgh1!')).toBeFalse(); // sin mayuscula
    expect(passRe.test('ABCDEFGH1!')).toBeFalse(); // sin minuscula
    expect(passRe.test('Abcdefghi!')).toBeFalse(); // sin numero
    expect(passRe.test('Abcdefgh12')).toBeFalse(); // sin especial
    expect(passRe.test('Abc1!')).toBeFalse(); // corta
    expect(passRe.test('Abcdefg 1!x')).toBeFalse(); // con espacios
  });

  it('generatePassword cumple el patron y los requisitos', () => {
    for (let i = 0; i < 20; i++) {
      const p = generatePassword();
      expect(passRe.test(p)).toBeTrue();
      expect(evaluatePasswordRequirements(p).every((r) => r.met)).toBeTrue();
    }
  });
});
