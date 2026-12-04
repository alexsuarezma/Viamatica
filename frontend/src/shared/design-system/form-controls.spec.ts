import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { vmTestProviders } from './core/testing';
import { VmDateComponent } from './date/vm-date.component';
import { VmFormFieldComponent } from './form-field/vm-form-field.component';
import { VmInputComponent } from './input/vm-input.component';
import { VmOption, VmSelectComponent } from './select/vm-select.component';
import { VmSwitchComponent } from './switch/vm-switch.component';

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, VmFormFieldComponent, VmInputComponent, VmSelectComponent, VmDateComponent, VmSwitchComponent],
  template: `
    <vm-form-field label="Name" forId="f-name" [control]="name">
      <vm-input [formControl]="name" inputId="f-name"></vm-input>
    </vm-form-field>
    <vm-input [formControl]="amount" type="number" inputId="f-amount"></vm-input>
    <vm-select [formControl]="role" [options]="options()" placeholder="Elija" inputId="f-role" [compareWith]="byId"></vm-select>
    <vm-date [formControl]="birth" min="2000-01-01" inputId="f-birth"></vm-date>
    <vm-switch [formControl]="active" label="Activo" inputId="f-active"></vm-switch>
  `
})
class HostComponent {
  name = new FormControl('', Validators.required);
  amount = new FormControl<string | number | null>(null);
  role = new FormControl<unknown>(null);
  birth = new FormControl<string | null>(null);
  active = new FormControl<boolean | null>(false);
  options = signal<VmOption[]>([
    { value: { id: 1 }, label: 'Admin' },
    { value: { id: 2 }, label: 'Asesor' }
  ]);
  byId = (a: unknown, b: unknown) => (a as { id: number })?.id === (b as { id: number })?.id;
}

describe('Controles de formulario vm-*', () => {
  let fixture: ComponentFixture<HostComponent>;
  let host: HostComponent;
  const q = <T extends HTMLElement>(sel: string) => (fixture.nativeElement as HTMLElement).querySelector<T>(sel)!;
  const flush = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
  };
  const type = (el: HTMLInputElement, value: string) => {
    el.value = value;
    el.dispatchEvent(new Event('input'));
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({ imports: [HostComponent], providers: vmTestProviders() });
    fixture = TestBed.createComponent(HostComponent);
    host = fixture.componentInstance;
    await flush();
  });

  describe('vm-input', () => {
    it('escribe el valor del formulario en el input y viceversa', async () => {
      host.name.setValue('Ana');
      await flush();
      expect(q<HTMLInputElement>('#f-name').value).toBe('Ana');

      type(q<HTMLInputElement>('#f-name'), 'Luis');
      expect(host.name.value).toBe('Luis');
    });

    it('type=number emite number (y null si está vacío)', async () => {
      type(q<HTMLInputElement>('#f-amount'), '12.5');
      expect(host.amount.value).toBe(12.5);
      type(q<HTMLInputElement>('#f-amount'), '');
      expect(host.amount.value).toBeNull();
    });

    it('respeta disabled del formulario', async () => {
      host.name.disable();
      await flush();
      expect(q<HTMLInputElement>('#f-name').disabled).toBeTrue();
    });

    it('enlaza aria-invalid y aria-describedby con el error de vm-form-field', async () => {
      expect(q('#f-name').getAttribute('aria-invalid')).toBeNull();
      host.name.markAsTouched();
      await flush();
      expect(q('#f-name').getAttribute('aria-invalid')).toBe('true');
      const describedBy = q('#f-name').getAttribute('aria-describedby')!;
      expect(describedBy).toBe('f-name-error');
      expect(q('#' + describedBy).textContent).toContain('ThisFieldIsRequired');
    });

    it('marca touched al perder el foco', async () => {
      q('#f-name').dispatchEvent(new Event('blur'));
      expect(host.name.touched).toBeTrue();
    });
  });

  describe('vm-select', () => {
    it('sin valor selecciona la opción vacía y emite null', async () => {
      const select = q<HTMLSelectElement>('#f-role');
      expect(select.selectedIndex).toBe(0);
      expect(select.options[0].textContent).toContain('Elija');
    });

    it('emite el valor de la opción elegida', async () => {
      const select = q<HTMLSelectElement>('#f-role');
      select.selectedIndex = 2;
      select.dispatchEvent(new Event('change'));
      expect(host.role.value).toEqual({ id: 2 });

      select.selectedIndex = 0;
      select.dispatchEvent(new Event('change'));
      expect(host.role.value).toBeNull();
    });

    it('usa compareWith para marcar la opción cuando el valor es otra instancia', async () => {
      host.role.setValue({ id: 2 });
      await flush();
      expect(q<HTMLSelectElement>('#f-role').selectedIndex).toBe(2);
    });
  });

  describe('vm-date', () => {
    it('lee y escribe yyyy-MM-dd y aplica min', async () => {
      host.birth.setValue('2010-05-01');
      await flush();
      const input = q<HTMLInputElement>('#f-birth');
      expect(input.value).toBe('2010-05-01');
      expect(input.getAttribute('min')).toBe('2000-01-01');

      type(input, '2011-06-02');
      expect(host.birth.value).toBe('2011-06-02');
      type(input, '');
      expect(host.birth.value).toBeNull();
    });
  });

  describe('vm-switch', () => {
    it('refleja y emite el estado booleano', async () => {
      const input = q<HTMLInputElement>('#f-active');
      expect(input.checked).toBeFalse();
      input.checked = true;
      input.dispatchEvent(new Event('change'));
      expect(host.active.value).toBeTrue();
      await flush();

      host.active.setValue(false);
      await flush();
      expect(input.checked).toBeFalse();
      expect(q('label[for="f-active"]').textContent).toContain('Activo');
    });
  });
});
