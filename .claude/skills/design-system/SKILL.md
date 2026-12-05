---
name: design-system
description: Convenciones del design system Angular del proyecto Viamatica (componentes vm-* en frontend/src/shared/design-system). Úsalo siempre que vayas a construir UI — grids, tablas, paginación, toolbars, filtros, inputs, selects, fechas, switches, formularios, carga de archivos, badges de estado, KPIs, gráficos, modales, confirmaciones, validadores — para reutilizar lo existente o promover el patrón al design system antes de duplicarlo en una pantalla.
---

# Design system `vm-*`

Ubicación: `frontend/src/shared/design-system/` · Tokens: `frontend/src/assets/sass/design-system/_tokens.scss` · Doc: `docs/design/design-system.md`.

## Regla de promoción

Un patrón de UI va al design system **antes** de usarse en una pantalla si:
- aparece (o va a aparecer) en **2 o más pantallas**, o
- es de una de estas familias, aunque hoy se use una vez: **grid/tabla, paginación, input/campo de formulario, upload, badge de estado, KPI/stat, gráfico, modal, confirmación, validador**.

Si una pantalla necesita una variante, se agrega un `@Input` al componente del DS; **no** se copia el markup.

## Catálogo (API resumida)

| Componente | Uso | API |
|---|---|---|
| `vm-data-grid` | listados con paginación/orden en servidor | `[columns]: VmColumn[]` (`{field, header, sortable?, width?, align?}`), `[rows]`, `[total]`, `[loading]`, `[error]`, `[page]`, `[pageSize]`, `[sortField]`, `[sortDirection]`, `(pageChange): number`, `(sortChange)`, `(retry)`, `<ng-template vmCell="campo" let-row>`, `<ng-template vmRowActions let-row>`; estados vacío/carga/error incluidos |
| `vm-pagination` | paginador suelto | `[page]`, `[pageSize]`, `[total]`, `(pageChange)` |
| `vm-page-toolbar` | buscador + filtros + acciones de la pantalla | `[(search)]`, `(searchSubmit)`, `[placeholder]`, `[showSearch]`; ranuras por atributo `filters` y `actions` |
| `vm-form-field` | label + control + ayuda + error | `label`, `[required]`, `hint`, `[control]`, `forId` (muestra el primer error localizado si el control está tocado/modificado) |
| `vm-input` / `vm-select` / `vm-date` / `vm-switch` | controles (ControlValueAccessor) | `inputId`; `type`, `icon`, `placeholder`; `[options]: VmOption[]`; `min`/`max` (`yyyy-MM-dd`); `label` (switch) |
| `vm-file-upload` (`file-upload/`) | arrastrar o elegir un `.xlsx`/`.csv`; valida extensión y tamaño en el cliente | `accept` (def. `.xlsx,.csv`), `[maxSizeMb]` (def. 5), `hint`, `[disabled]`, `inputId`, `(fileSelected): File \| null` (`null` al quitarlo) |
| `vm-import-result` (`import-result/`) | resumen de carga masiva (total, exitosos, fallidos) y tabla de errores por fila con descarga CSV | `[result]: VmImportResult` (requerido, espejo de `ImportResultDto`), `errorsFileName` (sin extensión) |
| `vm-status-badge` | estado con color | `[status]` (`ACT`, `PEN`, `INA`, `BLO`, `REC`, `FIN`, `ANU`…), `[label]` |
| `vm-stat-card` | KPI | `label`, `[value]`, `icon`, `tone`, `[delta]`, `[loading]` |
| `vm-chart` (`chart/`) | wrapper de ng-apexcharts con el estilo del DS; la pantalla debe ofrecer además una tabla equivalente | `[type]: 'bar' \| 'line' \| 'area'`, `[series]: VmChartSeries[]` (`{name, data}`), `[categories]`, `[height]` (def. 300), `[horizontal]`, `[colors]` (def. primario; paleta `VM_CHART_COLORS`), `ariaLabel`. **Importar desde `@shared/design-system/chart`**: no está en el barril para no arrastrar apexcharts al chunk compartido |
| `vm-desk-session-badge` (`desk-session-badge/`) | estado de la sesión de punto del asesor en el header | `[state]: 'none' \| 'active' \| 'closed'`, `[deskName]` |
| `vm-desk-card` (`desk-card/`) | tarjeta de un punto en el tablero de asignación: cupo, sesión abierta, ranuras de asesores | `[desk]: VmDeskCardData` (requerido), `[maxAdvisors]` (def. 2), `[canAssign]`, `[canUnassign]`, `[canForceClose]`, `[busy]`, `(assign): VmDeskCardData`, `(unassign): {desk, advisor}`, `(forceClose): VmDeskCardData` |
| `vm-catalog-page` (`catalog-page/`) | pantalla genérica de catálogo: buscador, filtro de estado, grid paginado en servidor, alta/edición en modal y borrado lógico; los registros de sistema no se borran | `[config]: VmCatalogConfig` (requerido: `title`, `permission`, `keyType: 'text3' \| 'auto-int'`, `hasCode?`, `hasActive?`, `newLabel`, `descriptionMaxLength`, `dataSource: VmCatalogDataSource` con `getAll/getForEdit/createOrEdit/delete`), `[pageSize]` (def. 10) |
| `vm-catalog-edit-modal` (`catalog-edit-modal/`) | modal de alta/edición de un ítem de catálogo; lo abre `vm-catalog-page` | `initialState`: `config`, `itemId` (`null` = alta); valida el código de 3 letras (`CATALOG_CODE_PATTERN`) |
| `vm-option-card` (`option-card/`) | tarjeta seleccionable (radio-card) dentro de un `fieldset`; contenido proyectado para detalle | `name` y `[value]` (requeridos), `[checked]`, `[disabled]`, `title`, `description`, `icon`, `meta` (p. ej. precio), `(selected): T` |
| `vm-ticket-code` (`ticket-code/`) | código de turno en monoespaciada, con chip de punto y hora | `[code]`, `size: 'lg' \| 'md'`, `[desk]`, `[time]` (ya formateada), `[announce]` (`role="status"` al cambiar) |
| `vm-stepper` (`stepper/`) | indicador de pasos horizontal | `[steps]: string[]` (localizados), `[current]` (base 0) |
| `vm-reason-dialog` (`reason-dialog/`) | modal para pedir un motivo (anular, rechazar) | `VmReasonDialogService.open(options): Observable<string \| null>` (motivo recortado o `null` si cancela); `VmReasonDialogOptions`: `title`, `subtitle`, `label`, `hint`, `confirmLabel`, `required`, `maxLength`, `danger`, `icon` |
| `vmInstant` / `vmBusinessDate` / `vmMoney` (`format/`) | pipes de formato | `vmInstant: 'datetime' \| 'time' \| 'date'` (moment, Date o ISO en hora de Guayaquil); `vmBusinessDate` (`yyyy-MM-dd` → `dd/MM/yyyy`, sin conversión de zona); `vmMoney` (`$ 35.00`). Funciones equivalentes `vmFormatInstant`, `vmFormatBusinessDate`, `vmFormatMoney` |
| `vm-empty-state` | sin datos / error | `icon`, `tone`, `title`, `message`, `<ng-content>` (CTA) |
| `vm-modal-header` / `vm-modal-footer` | modales | header: `title`, `subtitle`, `icon`, `iconColor`, `avatarText`, `(onCloseClick)`; footer: `saveLabel`, `cancelLabel`, `[saveDisabled]`, `[cancelDisabled]`, `[saving]`, `[showRequiredNote]`, `(onCancelClick)` |
| `vm-password-requirements` | checklist de contraseña | `[password]` |
| `vm-loading-bar` | barra global (ya está en el shell y en `account`) | lee `LoadingService` (`@shared/interceptors`); excluir requests con `SKIP_LOADING` |
| `vmBusy` (directiva) | overlay de carga en un bloque | `[vmBusy]="saving()"` |
| `VmConfirmService` | confirmación (sweetalert2) | `confirm(message, title?, {danger, confirmText, cancelText, icon}?) : Promise<boolean>` |
| `VmNotifyService` | toasts | `success/info/warn/error(message)` |
| `VmValidators` | validadores reactivos | `userName`, `password`, `identification`, `mobilePhone`, `minAge(16)`, `notEqualTo('campo')`, `matchField('campo')` |

Catálogo vivo con todos los estados: `/app/design-system`. Documentación completa: `docs/design/design-system.md`.

El arreglo `VM_DESIGN_SYSTEM` de `index.ts` incluye los componentes de F1 y F4 y los tres pipes, salvo `vm-reason-dialog` (se usa por `VmReasonDialogService`). `vm-file-upload` y `vm-import-result` se exportan por el barril pero no están en el arreglo: se importan uno a uno. `vm-chart` sólo se exporta desde `@shared/design-system/chart`.

Pendiente: los componentes de F4 y F5 no tienen spec propio y `docs/design/design-system.md` sólo los nombra; falta su documentación con ejemplos.

Los validadores replican **exactamente** las reglas del backend (`UserValidationRules`, VO `Identification`, `MobilePhone`); si cambias una, cambia la otra y sus tests.

## Reglas zoneless (Angular 18 sin zone.js)

- Componentes `standalone: true`, `changeDetection: ChangeDetectionStrategy.OnPush`.
- Entradas con `input()`/`@Input`, estado con `signal()`/`computed()`; `effect()` sólo para sincronizar con APIs externas.
- Callbacks de terceros (ngx-bootstrap `BsModalRef.onHidden`, sweetalert2, apexcharts, `setTimeout`) → actualizar una signal o `ChangeDetectorRef.markForCheck()`.
- `ControlValueAccessor` → llamar `markForCheck()` en `writeValue`.

## Estilo

- Componentes con archivos separados (`.ts`, `.html`, `.scss`), prefijo de selector `vm-`, clase `Vm{Nombre}Component`.
- Estilos con tokens (`var(--vm-*)` o variables SASS de `_tokens.scss`) y clases Metronic/BS5 (`card`, `table-row-dashed`, `badge-light-*`, `form-control-solid`). Nada de colores sueltos en pantallas.
- Textos por `l('Clave')`: los componentes del DS inyectan `VmLocalizer` (ligero, testeable) o reciben el texto ya localizado; las pantallas extienden `AppComponentBase`.
- Accesibilidad: `aria-label` en botones de ícono, `for`/`id` en labels, foco visible.

## Cómo agregar un componente

1. Verificar que no exista algo equivalente en el catálogo.
2. `frontend/src/shared/design-system/{nombre}/vm-{nombre}.component.{ts,html,scss}` + export en `shared/design-system/index.ts`.
3. Spec mínimo (`*.spec.ts`) con TestBed zoneless.
4. Agregarlo a esta tabla y a `docs/design/design-system.md` con un ejemplo de uso.
5. Si viene de un diseño, el artboard debe mostrar sus estados.
