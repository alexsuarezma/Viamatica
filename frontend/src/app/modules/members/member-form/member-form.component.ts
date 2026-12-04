import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ReactiveFormsModule } from '@angular/forms';
import { AppComponentBase } from '@shared/app-component-base';
import { VmDateComponent, VmFormFieldComponent, VmInputComponent } from '@shared/design-system';
import { MEMBER_LIMITS, MemberForm } from '../models/member-form';

/**
 * Campos del socio en 2 columnas (alta y edición). Lo usan el modal de Socios y el paso "Socio" de Atención.
 * El `FormGroup` lo crea el contenedor con `buildMemberForm()`.
 */
@Component({
  selector: 'app-member-form',
  standalone: true,
  imports: [ReactiveFormsModule, VmFormFieldComponent, VmInputComponent, VmDateComponent],
  templateUrl: './member-form.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class MemberFormComponent extends AppComponentBase implements OnInit {
  readonly form = input.required<MemberForm>();
  /** Identificación de sólo lectura (edición, o tomada de la búsqueda). */
  readonly lockIdentification = input(false);
  /** Texto bajo la identificación bloqueada (por defecto "No se puede modificar después del registro."). */
  readonly identificationHint = input<string>('');
  /** Prefijo de los `id` (evita duplicados si hay dos formularios en el DOM). */
  readonly idPrefix = input('member');

  readonly limits = MEMBER_LIMITS;
  readonly addressLength = signal(0);
  readonly maxBirthDate = new Date().toISOString().substring(0, 10);

  private readonly destroyRef = inject(DestroyRef);

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    const address = this.form().controls.address;
    this.addressLength.set(address.value.trim().length);
    address.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((v) => this.addressLength.set((v ?? '').trim().length));
  }

  id(field: string): string {
    return `${this.idPrefix()}-${field}`;
  }
}
