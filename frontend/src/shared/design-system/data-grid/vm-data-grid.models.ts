import { Directive, TemplateRef, inject, input } from '@angular/core';

export type VmSortDirection = 'asc' | 'desc';

export interface VmColumn {
  /** Propiedad de la fila a mostrar; también es el nombre de orden y de la plantilla `vmCell`. */
  field: string;
  /** Encabezado: clave de localización o texto. */
  header: string;
  sortable?: boolean;
  /** Ancho CSS (p. ej. `120px`, `20%`). */
  width?: string;
  align?: 'start' | 'center' | 'end';
}

export interface VmSortEvent {
  field: string;
  direction: VmSortDirection;
}

/** Contexto de las plantillas `vmCell` y `vmRowActions`. */
export interface VmRowContext<T = unknown> {
  $implicit: T;
  index: number;
}

/** Plantilla de celda: `<ng-template vmCell="status" let-row>…</ng-template>`. */
@Directive({ selector: 'ng-template[vmCell]', standalone: true })
export class VmCellDirective {
  readonly field = input.required<string>({ alias: 'vmCell' });
  readonly template = inject<TemplateRef<VmRowContext>>(TemplateRef);
}

/** Plantilla de la columna de acciones: `<ng-template vmRowActions let-row>…</ng-template>`. */
@Directive({ selector: 'ng-template[vmRowActions]', standalone: true })
export class VmRowActionsDirective {
  readonly template = inject<TemplateRef<VmRowContext>>(TemplateRef);
}
