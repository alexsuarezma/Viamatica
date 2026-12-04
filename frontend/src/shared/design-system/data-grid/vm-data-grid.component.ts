import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, contentChild, contentChildren, inject, input, output } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';
import { VmBusyDirective } from '../loading/vm-busy.directive';
import { VmEmptyStateComponent } from '../empty-state/vm-empty-state.component';
import { VmPaginationComponent } from '../pagination/vm-pagination.component';
import { VmCellDirective, VmColumn, VmRowActionsDirective, VmSortDirection, VmSortEvent } from './vm-data-grid.models';

/**
 * Tabla con paginación y orden en servidor. No pagina ni ordena localmente: emite `pageChange` y `sortChange`
 * y la pantalla vuelve a consultar. Estados: carga (overlay o skeleton), error (con reintento) y vacío.
 */
@Component({
  selector: 'vm-data-grid',
  standalone: true,
  imports: [NgTemplateOutlet, VmBusyDirective, VmEmptyStateComponent, VmPaginationComponent],
  templateUrl: './vm-data-grid.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmDataGridComponent<T = unknown> {
  readonly i18n = inject(VmLocalizer);

  readonly columns = input<VmColumn[]>([]);
  readonly rows = input<T[]>([]);
  /** Total de registros en el servidor. */
  readonly total = input<number>(0);
  readonly loading = input(false);
  /** Mensaje de error (ya localizado) o `true` para el mensaje genérico. */
  readonly error = input<string | boolean | null>(null);
  /** Página actual (base 1). */
  readonly page = input(1);
  readonly pageSize = input(10);
  readonly sortField = input<string | null>(null);
  readonly sortDirection = input<VmSortDirection>('asc');
  /** Propiedad única de la fila para `track`; si falta se usa el índice. */
  readonly rowKey = input<string | null>(null);
  readonly emptyTitle = input<string>('');
  readonly emptyMessage = input<string>('');
  readonly emptyIcon = input('ki-search-list');
  /** Encabezado de la columna de acciones (por defecto "Acciones"). */
  readonly actionsHeader = input<string>('Actions');
  readonly showFooter = input(true);

  /** Página solicitada (base 1). */
  readonly pageChange = output<number>();
  readonly sortChange = output<VmSortEvent>();
  /** Clic en "Reintentar" del estado de error. */
  readonly retry = output<void>();

  private readonly cellTemplates = contentChildren(VmCellDirective);
  readonly actionsTemplate = contentChild(VmRowActionsDirective);

  readonly cellMap = computed(() => new Map(this.cellTemplates().map((c) => [c.field(), c.template])));

  readonly hasError = computed(() => !!this.error());
  readonly errorText = computed(() => {
    const e = this.error();
    return typeof e === 'string' && e ? e : this.i18n.l('ErrorLoadingData');
  });
  readonly isEmpty = computed(() => !this.loading() && !this.hasError() && this.rows().length === 0);
  readonly colSpan = computed(() => this.columns().length + (this.actionsTemplate() ? 1 : 0));
  readonly totalText = computed(() => this.i18n.l('TotalRecordsCount', this.total()));

  cellValue(row: T, field: string): unknown {
    return (row as Record<string, unknown>)[field];
  }

  rowTrack(index: number, row: T): unknown {
    const key = this.rowKey();
    return key ? (row as Record<string, unknown>)[key] : index;
  }

  ariaSort(column: VmColumn): 'ascending' | 'descending' | 'none' | null {
    if (!column.sortable) {
      return null;
    }
    if (this.sortField() !== column.field) {
      return 'none';
    }
    return this.sortDirection() === 'asc' ? 'ascending' : 'descending';
  }

  sort(column: VmColumn): void {
    if (!column.sortable) {
      return;
    }
    const direction: VmSortDirection = this.sortField() === column.field && this.sortDirection() === 'asc' ? 'desc' : 'asc';
    this.sortChange.emit({ field: column.field, direction });
  }
}
