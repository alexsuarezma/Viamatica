import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { evaluatePasswordRequirements } from '@shared/helpers/user-validation';
import { VmLocalizer } from '../core/vm-localizer';

/** Checklist en vivo de los requisitos de la contraseña (fuente: `shared/helpers/user-validation.ts`). */
@Component({
  selector: 'vm-password-requirements',
  standalone: true,
  templateUrl: './vm-password-requirements.component.html',
  styleUrl: './vm-password-requirements.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmPasswordRequirementsComponent {
  readonly i18n = inject(VmLocalizer);

  password = input<string | undefined>();

  readonly requirements = computed(() => evaluatePasswordRequirements(this.password()));
}
