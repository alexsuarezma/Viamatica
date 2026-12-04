# Design system `vm-*`

Código: `frontend/src/shared/design-system/` · Tokens: `frontend/src/assets/sass/design-system/` · Catálogo vivo: `/app/design-system` (página **interna** de apoyo al chequeo de fidelidad; requiere el permiso `Pages.Roles`, no aparece en el menú ni forma parte del producto) · ADR: `ADR-007`.

Todos los componentes son **standalone**, `OnPush`, basados en signals (`input()`, `output()`, `model()`), con archivos `.ts` / `.html` / `.scss` separados. Importar desde `@shared/design-system` (`index.ts`). Los módulos NgModule heredados los reciben al importar `SharedModule`; los componentes standalone nuevos importan lo que usan o `...VM_DESIGN_SYSTEM`.

## Tokens

Archivo `_tokens.scss`: variables SASS (`$vm-primary`…) y custom properties `--vm-*` en `:root`.

| Token | Valor |
|---|---|
| `--vm-primary` / `-active` / `-light` | `#1F5FD1` / `#174BA8` / `#E6EEFB` |
| `--vm-sidebar` · `--vm-accent` · `--vm-bg` | `#0F1623` · `#5EEAD4` · `#F4F6F9` |
| `--vm-success` · `--vm-danger` · `--vm-warning` | `#0B6B5E` · `#D92D4A` · `#B7791F` |
| `--vm-radius-sm/md/lg/pill` | 0.475 / 0.75 / 0.85 rem / 50 rem |
| `--vm-space-1…8` | 0.25 a 2 rem |
| `--vm-shadow-sm/md/lg` | sombras suaves sobre `#0F1623` |

`_forms.scss` (clases `form-section-title`, `selectable-option`, `permission-list`, `switch-card`) y `_components.scss` (overlay `vmBusy`, resaltado de error en `vm-form-field`) completan los estilos globales.

## Servicios y utilidades

| Pieza | Uso |
|---|---|
| `VmLocalizer.l(key, ...args)` | localización ligera para componentes del DS (reemplaza `{0}`, `{1}`) |
| `VmValueAccessor<T>` | base de los controles `vm-input/select/date/switch` (`markForCheck` en `writeValue`) |
| `VmConfirmService.confirm(message, title?, {confirmText, cancelText, icon, danger})` | `Promise<boolean>` con sweetalert2 |
| `VmNotifyService.success/info/warn/error(message, title?)` | toasts (`abp.notify`) |
| `LoadingService` (`@shared/interceptors`) | `pending()` / `isLoading()` (signals); lo alimenta `LoadingInterceptor` |
| `SKIP_LOADING` (`HttpContextToken`) | excluye una request del loading (heartbeats, polling) |

## Componentes

### `vm-data-grid`
Tabla con orden y paginación **en servidor**: no ordena ni pagina localmente. Estados: carga (skeleton si no hay filas; overlay si hay), error (con "Reintentar") y vacío.

| API | Descripción |
|---|---|
| `[columns]: VmColumn[]` | `{ field, header (clave l()), sortable?, width?, align? }` |
| `[rows]`, `[total]`, `[loading]`, `[error]` | datos y estado (`error` = `true` o mensaje) |
| `[page]` (base 1), `[pageSize]`, `[sortField]`, `[sortDirection]` | estado actual, controlado por la pantalla |
| `[rowKey]`, `[emptyTitle]`, `[emptyMessage]`, `[emptyIcon]`, `[actionsHeader]`, `[showFooter]` | opciones |
| `(pageChange)` → `number` · `(sortChange)` → `{field, direction}` · `(retry)` | eventos |
| `<ng-template vmCell="campo" let-row>` · `<ng-template vmRowActions let-row>` | celdas y acciones por fila |

```html
<vm-data-grid [columns]="columns" [rows]="rows()" [total]="total()" [loading]="loading()" [error]="error()"
  [page]="page()" [pageSize]="10" [sortField]="sort().field" [sortDirection]="sort().direction"
  (pageChange)="load($event)" (sortChange)="onSort($event)" (retry)="load(1)">
  <ng-template vmCell="status" let-row><vm-status-badge [status]="row.statusCode"></vm-status-badge></ng-template>
  <ng-template vmRowActions let-row>
    <button type="button" class="btn btn-sm btn-light" (click)="edit(row)">{{ 'Edit' | localize }}</button>
  </ng-template>
</vm-data-grid>
```

### `vm-pagination`
`[page]` (base 1), `[pageSize]`, `[total]`, `[maxSize]=7`, `[autoHide]=false`, `(pageChange)`. Reemplaza a `abp-pagination-controls` (ya migrado en usuarios y roles; `ngx-pagination` se eliminó del proyecto). Siempre muestra a lo sumo `maxSize` elementos (mínimo 5), con elipsis; `page` fuera de rango se ajusta y `total` 0/nulo equivale a una página.

```html
<vm-pagination [page]="pageNumber" [pageSize]="pageSize" [total]="totalItems" (pageChange)="getDataPage($event)"></vm-pagination>
```

### `vm-page-toolbar`
`[(search)]`, `[placeholder]`, `[showSearch]`, `(searchSubmit)` (Enter). Ranuras por atributo: `filters` y `actions`.

```html
<vm-page-toolbar [(search)]="keyword" (searchSubmit)="load(1)">
  <button filters type="button" class="btn btn-light-primary">{{ 'Filter' | localize }}</button>
  <button actions type="button" class="btn btn-primary" (click)="create()">{{ 'Create' | localize }}</button>
</vm-page-toolbar>
```

### `vm-form-field`
`label` (clave o texto), `[required]`, `hint`, `[control]`, `forId`. Muestra el **primer error** localizado cuando el control está tocado o modificado. Mapeo de errores: `required`, `minlength`, `maxlength`, `email`, `pattern`, `userName`, `password`, `identification`, `mobilePhone`, `minAge`, `notEqualTo`, `matchField`.

```html
<vm-form-field label="EmailAddress" [required]="true" [control]="form.controls.email" forId="email">
  <vm-input formControlName="email" inputId="email" type="email" icon="ki-sms"></vm-input>
</vm-form-field>
```

### `vm-input` · `vm-select` · `vm-date` · `vm-switch`
ControlValueAccessor. Todos aceptan `inputId` (enlaza con `forId`). Dentro de un `vm-form-field`, `vm-input`, `vm-select` y `vm-date` exponen `aria-invalid` y `aria-describedby` (apuntando al mensaje de error) automáticamente.
- `vm-input`: `type` (`text|email|password|number|tel`), `icon`, `placeholder`, `maxlength`, `readonly`, `autocomplete`. Con `type="number"` el valor del formulario es `number` (o `null` si está vacío); en el resto, `string`.
- `vm-select`: `[options]: VmOption[]` (`{value, label, disabled?}`), `placeholder` (texto de la primera opción, que siempre existe y vale `null`), `[compareWith]` (por defecto `===`; para valores objeto recargados).
- `vm-date`: `min`, `max` (`yyyy-MM-dd`); el valor es string `yyyy-MM-dd`.
- `vm-switch`: `label`; el valor es `boolean`.

### `vm-status-badge`
`[status]` (código), `[label]` (texto localizado; si falta se muestra el código), `[tone]` opcional. Tonos: `ACT`/`FIN` success · `PEN`/`VEN` warning · `REC`/`BLO`/`CAN` danger · `ATE` primary · `CPL` info · `INA`/`ANU`/`REE` secondary.

### `vm-stat-card`
`label`, `[value]`, `icon`, `tone`, `[delta]` (%), `[loading]`.

### `vm-empty-state`
`icon`, `tone` (`primary|danger|gray`), `title`, `message`; el contenido proyectado es el CTA.

### `vm-modal-header` / `vm-modal-footer`
Sustituyen a `abp-modal-header/footer` con los mismos inputs y outputs.
- Header: `title`, `subtitle`, `icon`, `iconColor`, `avatarText`, `(onCloseClick)` (emite `MouseEvent`).
- Footer: `cancelLabel`, `saveLabel`, `cancelDisabled`, `saveDisabled`, `showRequiredNote`, `saving` (nuevo: spinner y bloqueo), `(onCancelClick)` (emite `MouseEvent`). El botón "guardar" es `type="submit"` (usar dentro de un `<form (ngSubmit)>`).

### `vm-password-requirements`
`[password]`. Checklist en vivo; la fuente de las reglas es `shared/helpers/user-validation.ts`.

### `vm-loading-bar` y `vmBusy`
`<vm-loading-bar>` va una vez por layout (ya está en `app.component.html` y `account.component.html`). `[vmBusy]="saving()"` pone un overlay con spinner sobre cualquier bloque.

## `VmValidators`

Espejo de las reglas del backend; si cambia una, cambian ambas y sus pruebas. **`minAge` calcula la edad con la fecha del navegador**; la regla autoritativa es la del backend (`Member.Register` con `IBusinessClock`, America/Guayaquil), por lo que el validador es sólo la primera línea y puede diferir un día en el borde de medianoche. Devuelven `null` si el valor está vacío (combinar con `Validators.required`).

| Validador | Regla | Error |
|---|---|---|
| `userName()` | `USER_NAME_PATTERN` (`UserValidationRules`) | `userName` |
| `password()` | `PASSWORD_PATTERN` (`UserValidationRules`) | `password` |
| `identification()` | `^\d{10,13}$` | `identification` |
| `mobilePhone()` | `^09\d{8}$` | `mobilePhone` |
| `minAge(16, today?)` | edad cumplida en la fecha actual | `minAge: {requiredAge, actualAge}` |
| `notEqualTo('campo')` | distinto del campo hermano | `notEqualTo` |
| `matchField('campo')` | igual al campo hermano | `matchField` |

`notEqualTo` y `matchField` se revalidan solas cuando cambia el campo hermano.

## Interceptores HTTP

Registrados una sola vez en `root.module.ts`, de afuera hacia adentro: `ApiHeadersInterceptor` (`X-Correlation-Id`, `X-Client-App: viamatica-web`, `Accept-Language: es-EC`) → `LoadingInterceptor` → `AuthErrorInterceptor` (respaldo sólo para errores que no son Blob, p. ej. `HttpClient` directo: 401 → login con `returnUrl`, 403 → mensaje localizado) → `AbpHttpInterceptor` (JWT y mensajes de error del servidor).

**401 centralizado:** `AppHttpConfigurationService` (subclase de `AbpHttpConfigurationService`, provista en `root.module.ts`) reemplaza el `location.href = '/'` de Abp: limpia token y cookie y navega a `/account/login?returnUrl=<ruta actual>`. `AppRouteGuard` también agrega `returnUrl`, y el login (`AppAuthService`) lo respeta. `returnUrl` sólo se acepta si es una ruta relativa interna (empieza con `/`, no con `//`, sin `\`, y no es de `/account`): `shared/auth/return-url.ts`.

## Pendientes del DS (llegan en F5)
`vm-file-upload`, `vm-import-result`, `vm-chart`.
