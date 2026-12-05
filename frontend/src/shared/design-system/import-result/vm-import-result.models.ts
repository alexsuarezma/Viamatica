/** Error de una fila (espejo de `ImportRowErrorDto`). `row` es la fila del archivo; la 1 es el encabezado. */
export interface VmImportRowError {
  row: number;
  field?: string | null;
  message: string;
}

/** Resultado de una carga masiva (espejo de `ImportResultDto`, contrato §7.2). */
export interface VmImportResult {
  total: number;
  succeeded: number;
  failed: number;
  errors: VmImportRowError[];
}
