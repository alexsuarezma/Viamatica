# ADR-007 — Frontend Angular 18 zoneless + design system `vm-*` + menú desde la BD

- **Estado:** Aceptado (plan aprobado, 2026-12-04)
- **Requisitos:** REQ-UI19, REQ-UI20, REQ-C01 a REQ-C07, REQ-UI03, REQ-UI04

## Contexto

El enunciado pide:

- desarrollo **modularizado** (obligatorio);
- **rutas que llamen a los módulos** (obligatorio);
- **protección de rutas** (obligatorio);
- un interceptor (opcional);
- mensajes de error y éxito, y loading;
- una plantilla de diseño;
- un **menú cargado desde la base de datos según el rol**, en un navbar o sidebar.

El front de la plantilla ya es Angular 18 **zoneless** (sin zone.js) con Metronic 8 demo27 sobre Bootstrap 5, login y backoffice ya rediseñados. Hay varias pantallas parecidas (grids, formularios, importaciones, KPIs) que conviene construir una sola vez.

## Decisión

1. **Se mantiene zoneless.**
   - Estado de pantalla en `signal()`/`computed()` y componentes `ChangeDetectionStrategy.OnPush`.
   - Los callbacks de terceros (ngx-bootstrap, sweetalert, apexcharts) actualizan signals o llaman `markForCheck()`.
   - Pruebas con TestBed zoneless (`npm run test:ci`).
2. **Módulos por dominio** en `src/app/modules/{dashboard,security,attention,members,memberships,catalogs}/`.
   - Componentes **standalone**, un componente por carpeta (`.ts` / `.html` / `.scss`, sin `template:` inline).
   - Cada módulo expone `{modulo}.routes.ts`, que `app-routing.module.ts` carga con `loadChildren` (lazy, un chunk por módulo).
3. **Protección de rutas.**
   - `permissionGuard` funcional (`canMatch` + `canActivate`) con `data: { permission: 'Pages.…' }`, que consulta los permisos de `AbpUserConfiguration`.
   - `anonymousOnlyGuard` en `/account`.
   - La API vuelve a validar con `[AbpAuthorize]`: el guard es experiencia de usuario, no seguridad.
4. **Menú desde la BD.**
   - `MenuService.getMyMenu()` → `Menu/GetMyMenu` (`fn_menu_by_user`: `RoleMenus` + ancestros) → signal → `SidebarMenuComponent` (sidebar de demo27, íconos Keenicons).
   - Además, el cliente filtra por `permissionName` (doble filtro).
   - El título del header sale del ítem activo (`LayoutStoreService.pageTitle`).
   - Los ítems y su asignación a roles salen sólo del seed (`MenuCreator`); no hay mantenimiento desde la aplicación (decisión del usuario, 2026-12-05).
5. **Design system `vm-*`** (`src/shared/design-system/`, tokens en `assets/sass/design-system/`):
   - `vm-data-grid` (paginación y orden en servidor; estados vacío, carga y error), `vm-pagination`, `vm-page-toolbar`;
   - `vm-form-field`, `vm-input`, `vm-select`, `vm-date`, `vm-switch` (ControlValueAccessor);
   - `vm-file-upload`, `vm-import-result`;
   - `vm-status-badge`, `vm-stat-card`, `vm-chart` (ng-apexcharts, MIT);
   - `vm-modal-*`, `vm-empty-state`, `vm-password-requirements`, `vm-loading-bar`, `vmBusy`;
   - `VmConfirmService`, `VmNotifyService`;
   - validadores `username`, `password`, `identification`, `mobilePhone`, `minAge`, `notEqualTo`, `matchField`, espejo de las reglas del backend.
   
   Regla de promoción: un patrón usado en 2 o más pantallas, o cualquier grid, input, upload, badge o KPI, se crea primero en el design system.
6. **HTTP.**
   - `provideHttpClient(withInterceptorsFromDi())` una sola vez.
   - Interceptores: `AbpHttpInterceptor` (JWT), `ApiHeadersInterceptor` (`X-Correlation-Id`, `X-Client-App`, `Accept-Language`), `LoadingInterceptor` (`LoadingService`) y `AuthErrorInterceptor` (401 → login).
   - Llamadas por proxies NSwag; `HttpClient` directo sólo para uploads y SignalR.
7. **Diseño antes de código.** Cada pantalla se diseña y aprueba en Claude Design (skill `claude-design`) antes de implementarse.

## Consecuencias

- **+** Cumple los obligatorios de frontend de forma verificable: estructura `modules/`, `loadChildren`, guards con pruebas.
- **+** Consistencia visual y menos código duplicado. Los validadores comparten reglas con el backend.
- **+** El menú se cambia por rol sin desplegar código.
- **−** Zoneless exige disciplina: un callback de terceros que no avisa deja la vista desactualizada. Se revisa en el code review.
- **−** Hay que construir el design system antes de las pantallas (F1-08), lo que suma tiempo al inicio.
- **−** La plantilla mezcla NgModules antiguos (`users`, `roles`, `home`) con standalone nuevos. Se convive imitando el archivo vecino.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Volver a zone.js | Contradice la base del proyecto y aporta peor rendimiento. Las signals ya están adoptadas. |
| Menú fijo en el front filtrado por permisos | No cumple "el menú debe cargarse desde la base de datos". |
| Angular Material / PrimeNG | Choca con Metronic (plantilla elegida) y suma otra librería visual. |
| NgModules por feature (sin standalone) | Más boilerplate. Angular 18 recomienda standalone + `loadChildren` de rutas. |
