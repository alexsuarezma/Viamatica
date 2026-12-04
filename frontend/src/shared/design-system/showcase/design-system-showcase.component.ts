import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { VM_DESIGN_SYSTEM } from '../index';
import { VmColumn, VmSortEvent } from '../data-grid/vm-data-grid.models';
import { VmOption } from '../select/vm-select.component';
import { VmConfirmService } from '../services/vm-confirm.service';
import { VmNotifyService } from '../services/vm-notify.service';
import { VmValidators } from '../validators/vm-validators';

interface DemoRow {
  id: number;
  name: string;
  identification: string;
  status: string;
}

const ALL_ROWS: DemoRow[] = Array.from({ length: 27 }, (_, i) => ({
  id: i + 1,
  name: `Socio de ejemplo ${i + 1}`,
  identification: `17${String(10000000 + i * 137).padStart(8, '0')}`,
  status: ['ACT', 'PEN', 'INA', 'BLO', 'REC'][i % 5]
}));

/**
 * Catálogo vivo del design system (`/app/design-system`). Página interna para el chequeo de fidelidad:
 * muestra cada componente `vm-*` con sus estados. Los textos de esta página son de demostración.
 */
@Component({
  selector: 'vm-design-system-showcase',
  standalone: true,
  imports: [ReactiveFormsModule, ...VM_DESIGN_SYSTEM],
  templateUrl: './design-system-showcase.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DesignSystemShowcaseComponent {
  private readonly confirmService = inject(VmConfirmService);
  private readonly notifyService = inject(VmNotifyService);

  readonly columns: VmColumn[] = [
    { field: 'name', header: 'Name', sortable: true },
    { field: 'identification', header: 'Identificación', sortable: true },
    { field: 'status', header: 'IsActive' }
  ];

  readonly state = signal<'data' | 'loading' | 'empty' | 'error'>('data');
  readonly page = signal(1);
  readonly pageSize = 5;
  readonly sort = signal<VmSortEvent>({ field: 'name', direction: 'asc' });
  readonly search = signal('');
  readonly busy = signal(false);
  readonly password = signal('');

  readonly roleOptions: VmOption[] = [
    { value: 1, label: 'Administrador' },
    { value: 2, label: 'Supervisor' },
    { value: 3, label: 'Asesor' }
  ];

  readonly form = new FormGroup({
    userName: new FormControl('', [Validators.required, VmValidators.userName()]),
    identification: new FormControl('', [Validators.required, VmValidators.identification()]),
    mobilePhone: new FormControl('', [Validators.required, VmValidators.mobilePhone()]),
    emergencyPhone: new FormControl('', [Validators.required, VmValidators.mobilePhone(), VmValidators.notEqualTo('mobilePhone')]),
    birthDate: new FormControl('', [Validators.required, VmValidators.minAge(16)]),
    role: new FormControl<number | null>(null, Validators.required),
    password: new FormControl('', [Validators.required, VmValidators.password()]),
    confirm: new FormControl('', [Validators.required, VmValidators.matchField('password')]),
    active: new FormControl(true)
  });

  get rows(): DemoRow[] {
    switch (this.state()) {
      case 'empty':
      case 'error':
        return [];
      default: {
        const { field, direction } = this.sort();
        const sorted = [...ALL_ROWS].sort((a, b) =>
          String(a[field as keyof DemoRow]).localeCompare(String(b[field as keyof DemoRow]), 'es', { numeric: true })
        );
        if (direction === 'desc') {
          sorted.reverse();
        }
        const start = (this.page() - 1) * this.pageSize;
        return sorted.slice(start, start + this.pageSize);
      }
    }
  }

  get total(): number {
    return this.state() === 'data' || this.state() === 'loading' ? ALL_ROWS.length : 0;
  }

  onSort(event: VmSortEvent): void {
    this.sort.set(event);
    this.page.set(1);
  }

  touchAll(): void {
    this.form.markAllAsTouched();
  }

  toggleBusy(): void {
    this.busy.set(true);
    setTimeout(() => this.busy.set(false), 1500);
  }

  async askConfirm(): Promise<void> {
    const ok = await this.confirmService.confirm('Esta acción no se puede deshacer.', '¿Eliminar el registro?', { danger: true });
    if (ok) {
      this.notifyService.success('Confirmado');
    } else {
      this.notifyService.info('Cancelado');
    }
  }

  notify(kind: 'success' | 'info' | 'warn' | 'error'): void {
    this.notifyService[kind]('Mensaje de ejemplo');
  }
}
