import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { AppConsts } from '@shared/AppConsts';
import { VmImportResult } from '@shared/design-system';
import { ImportResource, ImportTemplateFormat } from './import.models';

/** Respuesta envuelta de ABP (`{ result, success, error }`). */
interface AbpResponse<T> {
  result?: T;
  success?: boolean;
}

/**
 * Carga masiva contra `ImportController` (contrato §7.2). Usa `HttpClient` directo porque el controller no tiene
 * proxy NSwag (multipart y descarga de archivos); los interceptores de la app agregan el token y las cabeceras.
 */
@Injectable({ providedIn: 'root' })
export class ImportService {
  private readonly http = inject(HttpClient);

  upload(resource: ImportResource, file: File): Observable<VmImportResult> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http
      .post<AbpResponse<VmImportResult> & Partial<VmImportResult>>(this.url(resource), form)
      .pipe(map((body) => (body?.result ?? body) as VmImportResult));
  }

  /** Descarga la plantilla y la guarda con su nombre (`plantilla-{recurso}.{formato}`). */
  downloadTemplate(resource: ImportResource, format: ImportTemplateFormat, fileName: string): Observable<void> {
    return this.http
      .get(`${this.url(resource)}/template`, { params: { format }, responseType: 'blob' })
      .pipe(
        map((blob) => {
          const url = URL.createObjectURL(blob);
          const link = document.createElement('a');
          link.href = url;
          link.download = `${fileName}.${format}`;
          link.click();
          URL.revokeObjectURL(url);
        })
      );
  }

  /** Mensaje de un error del API (`error.message` de ABP) o `null` si no trae uno. */
  static errorMessage(error: unknown): string | null {
    const body = (error as { error?: { error?: { message?: string } } } | null)?.error;
    return body?.error?.message ?? null;
  }

  private url(resource: ImportResource): string {
    return `${AppConsts.remoteServiceBaseUrl}/api/import/${resource}`;
  }
}
