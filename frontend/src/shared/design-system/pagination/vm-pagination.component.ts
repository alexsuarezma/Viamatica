import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';

export interface VmPageItem {
  /** Número de página, o `null` para los puntos suspensivos. */
  page: number | null;
  label: string;
}

/** Paginador (páginas base 1). Reemplaza a `abp-pagination-controls` (ngx-pagination). */
@Component({
  selector: 'vm-pagination',
  standalone: true,
  templateUrl: './vm-pagination.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmPaginationComponent {
  readonly i18n = inject(VmLocalizer);

  /** Página actual (base 1). */
  readonly page = input(1);
  readonly pageSize = input(10);
  /** Total de registros del servidor. */
  readonly total = input<number | null | undefined>(0);
  /** Máximo de botones numéricos visibles. */
  readonly maxSize = input(7);
  /** Oculta el paginador cuando hay una sola página. */
  readonly autoHide = input(false);

  readonly pageChange = output<number>();

  readonly totalPages = computed(() => {
    const size = Math.max(1, this.pageSize());
    return Math.max(1, Math.ceil((this.total() ?? 0) / size));
  });

  readonly current = computed(() => Math.min(Math.max(1, this.page()), this.totalPages()));

  readonly items = computed<VmPageItem[]>(() => {
    const total = this.totalPages();
    const current = this.current();
    const max = Math.max(5, this.maxSize());
    const all = (from: number, to: number): VmPageItem[] =>
      Array.from({ length: to - from + 1 }, (_, i) => ({ page: from + i, label: String(from + i) }));

    if (total <= max) {
      return all(1, total);
    }
    const ellipsis: VmPageItem = { page: null, label: '…' };
    // Siempre exactamente `max` elementos: extremos + elipsis + ventana alrededor de la actual
    if (current <= max - 3) {
      return [...all(1, max - 2), ellipsis, { page: total, label: String(total) }];
    }
    if (current >= total - (max - 4)) {
      return [{ page: 1, label: '1' }, ellipsis, ...all(total - (max - 3), total)];
    }
    const windowSize = max - 4;
    const start = current - Math.floor((windowSize - 1) / 2);
    return [{ page: 1, label: '1' }, ellipsis, ...all(start, start + windowSize - 1), ellipsis, { page: total, label: String(total) }];
  });

  readonly hidden = computed(() => this.autoHide() && this.totalPages() <= 1);

  go(page: number | null): void {
    if (page === null || page < 1 || page > this.totalPages() || page === this.current()) {
      return;
    }
    this.pageChange.emit(page);
  }
}
