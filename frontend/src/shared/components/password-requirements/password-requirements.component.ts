import { ChangeDetectionStrategy, Component, Injector, computed, input } from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { evaluatePasswordRequirements } from '@shared/helpers/user-validation';

/** Checklist en vivo de los requisitos de la contraseña. */
@Component({
    selector: 'password-requirements',
    standalone: true,
    templateUrl: './password-requirements.component.html',
    styleUrl: './password-requirements.component.scss',
    changeDetection: ChangeDetectionStrategy.OnPush
})
export class PasswordRequirementsComponent extends AppComponentBase {
    password = input<string | undefined>();

    readonly requirements = computed(() => evaluatePasswordRequirements(this.password()));

    constructor(injector: Injector) {
        super(injector);
    }
}
