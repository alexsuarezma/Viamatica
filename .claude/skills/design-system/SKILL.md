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
| `vm-file-upload` | arrastrar/seleccionar xlsx/csv | `accept`, `[maxSizeMb]`, `(fileSelected)` |
| `vm-import-result` | resultado de carga masiva por fila | `[result]: ImportResultDto` |
| `vm-status-badge` | estado con color | `[status]` (`ACT`, `PEN`, `INA`, `BLO`, `REC`, `FIN`, `ANU`…), `[label]` |
| `vm-stat-card` | KPI | `label`, `[value]`, `icon`, `tone`, `[delta]`, `[loading]` |
| `vm-chart` | wrapper de ng-apexcharts | `[type]`, `[series]`, `[categories]`, `[height]` |
| `vm-empty-state` | sin datos / error | `icon`, `tone`, `title`, `message`, `<ng-content>` (CTA) |
| `vm-modal-header` / `vm-modal-footer` | modales | header: `title`, `subtitle`, `icon`, `iconColor`, `avatarText`, `(onCloseClick)`; footer: `saveLabel`, `cancelLabel`, `[saveDisabled]`, `[cancelDisabled]`, `[saving]`, `[showRequiredNote]`, `(onCancelClick)` |
| `vm-password-requirements` | checklist de contraseña | `[password]` |
| `vm-loading-bar` | barra global (ya está en el shell y en `account`) | lee `LoadingService` (`@shared/interceptors`); excluir requests con `SKIP_LOADING` |
| `vmBusy` (directiva) | overlay de carga en un bloque | `[vmBusy]="saving()"` |
| `VmConfirmService` | confirmación (sweetalert2) | `confirm(message, title?, {danger, confirmText, cancelText, icon}?) : Promise<boolean>` |
| `VmNotifyService` | toasts | `success/info/warn/error(message)` |
| `VmValidators` | validadores reactivos | `userName`, `password`, `identification`, `mobilePhone`, `minAge(16)`, `notEqualTo('campo')`, `matchField('campo')` |

Catálogo vivo con todos los estados: `/app/design-system`. Documentación completa: `docs/design/design-system.md`. `vm-file-upload`, `vm-import-result` y `vm-chart` llegan en F5.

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
