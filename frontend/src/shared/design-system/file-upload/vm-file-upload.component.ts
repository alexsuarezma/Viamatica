import { ChangeDetectionStrategy, Component, ElementRef, inject, input, output, signal, viewChild } from '@angular/core';
import { VmLocalizer } from '../core/vm-localizer';

/**
 * Selector de archivo con arrastrar y soltar. Valida extensión (`accept`) y tamaño (`maxSizeMb`) en el cliente;
 * el servidor vuelve a validar. Emite el archivo válido o `null` al quitarlo.
 */
@Component({
  selector: 'vm-file-upload',
  standalone: true,
  templateUrl: './vm-file-upload.component.html',
  styleUrl: './vm-file-upload.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmFileUploadComponent {
  readonly i18n = inject(VmLocalizer);

  /** Extensiones separadas por coma (p. ej. `.xlsx,.csv`). */
  readonly accept = input('.xlsx,.csv');
  readonly maxSizeMb = input(5);
  /** Texto bajo el área (ya localizado), p. ej. límites del archivo. */
  readonly hint = input<string>('');
  readonly disabled = input(false);
  readonly inputId = input('vmFileUpload');

  readonly fileSelected = output<File | null>();

  readonly file = signal<File | null>(null);
  readonly error = signal<string | null>(null);
  readonly dragging = signal(false);

  private readonly fileInput = viewChild.required<ElementRef<HTMLInputElement>>('fileInput');

  browse(): void {
    if (!this.disabled()) {
      this.fileInput().nativeElement.click();
    }
  }

  onInputChange(event: Event): void {
    const target = event.target as HTMLInputElement;
    this.select(target.files?.[0] ?? null);
    target.value = '';
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    if (!this.disabled()) {
      this.dragging.set(true);
    }
  }

  onDragLeave(): void {
    this.dragging.set(false);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    if (!this.disabled()) {
      this.select(event.dataTransfer?.files?.[0] ?? null);
    }
  }

  clear(): void {
    this.file.set(null);
    this.error.set(null);
    this.fileSelected.emit(null);
  }

  formatSize(bytes: number): string {
    return bytes >= 1024 * 1024 ? `${(bytes / 1024 / 1024).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;
  }

  private select(file: File | null): void {
    if (!file) {
      return;
    }
    const allowed = this.accept()
      .split(',')
      .map((ext) => ext.trim().toLowerCase())
      .filter((ext) => !!ext);
    const name = file.name.toLowerCase();
    if (allowed.length && !allowed.some((ext) => name.endsWith(ext))) {
      this.reject(this.i18n.l('Import.OnlyXlsxCsv'));
      return;
    }
    if (file.size > this.maxSizeMb() * 1024 * 1024) {
      this.reject(this.i18n.l('ImportFileTooLarge', this.maxSizeMb()));
      return;
    }
    this.error.set(null);
    this.file.set(file);
    this.fileSelected.emit(file);
  }

  private reject(message: string): void {
    this.file.set(null);
    this.error.set(message);
    this.fileSelected.emit(null);
  }
}
