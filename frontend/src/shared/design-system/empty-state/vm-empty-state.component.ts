import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Estado vacío / error de una lista o bloque. El contenido proyectado es el CTA opcional. */
@Component({
  selector: 'vm-empty-state',
  standalone: true,
  templateUrl: './vm-empty-state.component.html',
  styleUrl: './vm-empty-state.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmEmptyStateComponent {
  /** Clase Keenicons (p. ej. `ki-search-list`). */
  readonly icon = input('ki-search-list');
  readonly tone = input<'primary' | 'danger' | 'gray'>('gray');
  readonly title = input<string>('');
  readonly message = input<string>('');
}
