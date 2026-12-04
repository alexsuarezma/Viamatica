import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, Validators } from '@angular/forms';
import { VmLocalizer } from '../core/vm-localizer';
import { VmValidators } from '../validators/vm-validators';
import { VmFormFieldComponent } from './vm-form-field.component';

describe('VmFormFieldComponent', () => {
  let fixture: ComponentFixture<VmFormFieldComponent>;

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const flush = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [VmFormFieldComponent],
      providers: [
        provideExperimentalZonelessChangeDetection(),
        { provide: VmLocalizer, useValue: { l: (key: string, ...args: unknown[]) => [key, ...args].join('|') } }
      ]
    });
    fixture = TestBed.createComponent(VmFormFieldComponent);
  });

  it('muestra etiqueta, marca de obligatorio y ayuda', async () => {
    fixture.componentRef.setInput('label', 'Name');
    fixture.componentRef.setInput('required', true);
    fixture.componentRef.setInput('hint', 'Ayuda');
    await flush();

    const label = (fixture.nativeElement as HTMLElement).querySelector('label')!;
    expect(label.textContent).toContain('Name');
    expect(label.classList).toContain('required');
    expect(text()).toContain('Ayuda');
  });

  it('no muestra error hasta que el control se toca', async () => {
    const control = new FormControl('', Validators.required);
    fixture.componentRef.setInput('control', control);
    await flush();
    expect(text()).not.toContain('ThisFieldIsRequired');

    control.markAsTouched();
    await flush();
    expect(text()).toContain('ThisFieldIsRequired');
  });

  it('muestra el primer error localizado con su argumento y oculta la ayuda', async () => {
    const control = new FormControl('abc', [Validators.minLength(5)]);
    fixture.componentRef.setInput('control', control);
    fixture.componentRef.setInput('hint', 'Ayuda');
    control.markAsDirty();
    await flush();

    expect(text()).toContain('PleaseEnterAtLeastNCharacter|5');
    expect(text()).not.toContain('Ayuda');
  });

  it('traduce errores de VmValidators y se actualiza al corregir el valor', async () => {
    const control = new FormControl('123', [VmValidators.identification()]);
    fixture.componentRef.setInput('control', control);
    control.markAsTouched();
    await flush();
    expect(text()).toContain('InvalidIdentification');

    control.setValue('1712345678');
    await flush();
    expect(text()).not.toContain('InvalidIdentification');
  });
});
