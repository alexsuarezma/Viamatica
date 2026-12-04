import { Observable } from 'rxjs';

/** `text3`: la clave es un código de 3 letras (`ACT`); `auto-int`: Id numérico autogenerado. */
export type VmCatalogKeyType = 'text3' | 'auto-int';

export type VmCatalogKey = string | number;

/** Registro de catálogo normalizado (cualquier `CatalogDto<TKey>` del backend). */
export interface VmCatalogItem {
  id: VmCatalogKey;
  description: string;
  isActive: boolean;
  isSystem: boolean;
  /** Código de 3 letras de los catálogos con Id numérico y código (estados de atención). */
  code?: string;
}

export interface VmCatalogQuery {
  filter?: string;
  isActive?: boolean;
  /** `Id` o `Description`, con ` desc` opcional (orden permitido por `CatalogAppServiceBase`). */
  sorting?: string;
  skipCount: number;
  maxResultCount: number;
}

export interface VmCatalogPage {
  items: VmCatalogItem[];
  totalCount: number;
}

/** Datos para `CreateOrEdit`: en altas de `text3` el código viaja como `id`. */
export interface VmCatalogSaveInput {
  id: VmCatalogKey | null;
  isNew: boolean;
  description: string;
  isActive: boolean;
  code?: string;
}

/** Adaptador del AppService del catálogo (lo arma la pantalla con su proxy NSwag). */
export interface VmCatalogDataSource {
  getAll(query: VmCatalogQuery): Observable<VmCatalogPage>;
  getForEdit(id: VmCatalogKey): Observable<VmCatalogItem>;
  createOrEdit(input: VmCatalogSaveInput): Observable<VmCatalogItem>;
  delete(id: VmCatalogKey): Observable<void>;
}

export interface VmCatalogConfig {
  /** Nombre del catálogo (clave de localización, p. ej. `Menu.UserStatuses`). */
  title: string;
  /** Permiso base `Pages.X.Y`; las acciones usan `.Create`, `.Edit` y `.Delete`. */
  permission: string;
  keyType: VmCatalogKeyType;
  /** Id numérico con código de 3 letras aparte (estados de atención). */
  hasCode?: boolean;
  /** El catálogo se puede activar/inactivar (formas de pago); agrega filtro, columna y switch. */
  hasActive?: boolean;
  /** Texto del botón de alta (clave de localización). */
  newLabel: string;
  descriptionMaxLength: number;
  dataSource: VmCatalogDataSource;
}

/** Estado inicial del modal de edición (`initialState` de ngx-bootstrap). */
export interface VmCatalogEditState {
  config?: VmCatalogConfig;
  itemId?: VmCatalogKey | null;
}

/** Código de catálogo: espejo de `CatalogConsts.CodeRegex`. */
export const CATALOG_CODE_PATTERN = /^[A-Z]{3}$/;
