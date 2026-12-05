/** Recurso de `ImportController` (`api/import/{resource}`). */
export type ImportResource = 'users' | 'members';

export type ImportTemplateFormat = 'xlsx' | 'csv';

/** Configuración del modal de carga masiva para una pantalla (textos como claves de localización). */
export interface ImportDialogConfig {
  resource: ImportResource;
  /** Clave del título del modal. */
  titleKey: string;
  /** Columnas de la plantilla, en orden (contrato §7.2). */
  columns: string[];
  /** Columnas opcionales (se marcan en los chips). */
  optionalColumns?: string[];
  /** Claves de avisos que se muestran bajo el paso 2. */
  noteKeys?: string[];
}
