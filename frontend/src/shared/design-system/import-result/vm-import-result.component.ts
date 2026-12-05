import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';
import { VmStatCardComponent } from '../stat-card/vm-stat-card.component';
import { VmImportResult } from './vm-import-result.models';

/** Resumen de una carga masiva (total, exitosos, fallidos) y tabla de errores por fila con descarga en CSV. */
@Component({
  selector: 'vm-import-result',
  standalone: true,
  imports: [VmStatCardComponent],
  templateUrl: './vm-import-result.component.html',
  styleUrl: './vm-import-result.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmImportResultComponent {
  readonly i18n = inject(VmLocalizer);

  readonly result = input.required<VmImportResult>();
  /** Nombre del archivo de errores descargado (sin extensión). */
  readonly errorsFileName = input('errores-importacion');

  downloadErrors(): void {
    const quote = (value: unknown): string => `"${String(value ?? '').replace(/"/g, '""')}"`;
    const header = [this.i18n.l('Import.Row'), this.i18n.l('Import.Field'), this.i18n.l('Import.Message')];
    const lines = [header, ...this.result().errors.map((e) => [e.row, e.field ?? '', e.message])].map((cols) =>
      cols.map(quote).join(';')
    );
    // BOM para que Excel muestre bien las tildes; ';' como separador de es-EC.
    const blob = new Blob(['\uFEFF' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `${this.errorsFileName()}.csv`;
    link.click();
    URL.revokeObjectURL(url);
  }
}
