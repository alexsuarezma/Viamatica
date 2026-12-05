import { ChangeDetectionStrategy, Component, Injector, inject, signal } from '@angular/core';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { Subject } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import {
  VmFileUploadComponent,
  VmImportResult,
  VmImportResultComponent,
  VmModalFooterComponent,
  VmModalHeaderComponent
} from '@shared/design-system';
import { ImportDialogConfig, ImportTemplateFormat } from '../import.models';
import { ImportService } from '../import.service';

/**
 * Modal de carga masiva (handoffs `security-users.md` § UserImport y `members-members.md`): descarga de plantilla,
 * selección del archivo, envío y resultado por fila. Lo comparten Usuarios y Socios, por eso vive en `@shared/import`
 * y no en un módulo; las piezas visuales (`vm-file-upload`, `vm-import-result`) son del design system.
 * Se abre con `BsModalService.show(ImportDialogComponent, { initialState: { config } })`; emite `imported` al terminar.
 */
@Component({
  selector: 'app-import-dialog',
  standalone: true,
  imports: [VmModalHeaderComponent, VmModalFooterComponent, VmFileUploadComponent, VmImportResultComponent],
  templateUrl: './import-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ImportDialogComponent extends AppComponentBase {
  readonly modalRef = inject(BsModalRef);
  private readonly importService = inject(ImportService);

  /** Lo asigna `initialState`. */
  config!: ImportDialogConfig;

  readonly imported = new Subject<VmImportResult>();

  readonly file = signal<File | null>(null);
  readonly uploading = signal(false);
  readonly downloading = signal<ImportTemplateFormat | null>(null);
  readonly result = signal<VmImportResult | null>(null);
  readonly error = signal<string | null>(null);

  readonly formats: ImportTemplateFormat[] = ['xlsx', 'csv'];

  constructor(injector: Injector) {
    super(injector);
  }

  isOptional(column: string): boolean {
    return this.config.optionalColumns?.includes(column) ?? false;
  }

  onFileSelected(file: File | null): void {
    this.file.set(file);
    this.error.set(null);
  }

  downloadTemplate(format: ImportTemplateFormat): void {
    this.downloading.set(format);
    this.importService
      .downloadTemplate(this.config.resource, format, this.templateFileName())
      .pipe(finalize(() => this.downloading.set(null)))
      .subscribe();
  }

  submit(): void {
    const file = this.file();
    if (!file || this.uploading()) {
      return;
    }
    this.uploading.set(true);
    this.error.set(null);
    this.importService
      .upload(this.config.resource, file)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.notify.success(this.l('Import.Summary', result.succeeded, result.total, result.failed));
          this.imported.next(result);
        },
        error: (error: unknown) => this.error.set(ImportService.errorMessage(error) ?? this.l('ErrorLoadingData'))
      });
  }

  importAnother(): void {
    this.result.set(null);
    this.file.set(null);
    this.error.set(null);
  }

  close(): void {
    if (!this.uploading()) {
      this.modalRef.hide();
    }
  }

  private templateFileName(): string {
    return this.config.resource === 'users' ? 'plantilla-usuarios' : 'plantilla-socios';
  }
}
