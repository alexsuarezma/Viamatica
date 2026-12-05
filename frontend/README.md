# Frontend — SPA de gestión de atención

SPA en Angular 18 **sin zone.js** (zoneless) con la plantilla Metronic 8 (demo27) sobre Bootstrap 5 y ngx-bootstrap. Es la carpeta **Frontend** del enunciado. Decisiones en [ADR-007](../docs/arquitectura/adr/ADR-007-frontend-zoneless-design-system-menu-bd.md).

- Componentes standalone con `ChangeDetectionStrategy.OnPush`; el estado de pantalla vive en `signal()`/`computed()`.
- Las pantallas extienden `AppComponentBase` (`l()`, `isGranted()`, `notify`, `message`).
- Textos localizados desde el backend (`Project-es-EC.xml`); el front no tiene archivos de idioma.
- Íconos Keenicons (`ki-outline ki-*`), fuente Inter, primario `#1F5FD1`, sidebar `#0F1623`, acento `#5EEAD4`.
- Gráficos con ng-apexcharts 1.11.0 + apexcharts 3.54.1 (MIT).

## Requisitos

- Node.js con npm compatible con Angular 18.
- La API corriendo (local en `https://localhost:44311` o el stack de Docker).

`npm ci` usa `legacy-peer-deps` (ver `.npmrc`) por `abp-ng2-module@10`.

## Comandos

```bash
npm ci
npm start          # ng serve en http://localhost:4200
npm run lint       # ESLint sobre src (.ts y .html)
npm run test:ci    # Karma + Chrome headless, una pasada
npm run build      # build de producción en dist/
```

## URL del API

| Archivo | Se usa en | Valor |
|---|---|---|
| `src/assets/appconfig.json` | `npm start` (`environment.ts`) | `remoteServiceBaseUrl: https://localhost:44311`, `appBaseUrl: http://localhost:4200` |
| `src/assets/appconfig.production.json` | `npm run build` (`environment.prod.ts`) | Vacíos: la SPA y la API comparten origen detrás de nginx |

Para apuntar a otra API en desarrollo, cambiar `remoteServiceBaseUrl` en `appconfig.json`. La API debe incluir el origen del front en `App__CorsOrigins`.

## Estructura

```
src/
  account/                     layout de login, login, forgot-password, reset-password
  app/
    app.component.html         shell del backoffice (sidebar demo27, header)
    app-routing.module.ts      rutas /app/* con loadChildren por módulo
    layout/                    header, sidebar, sidebar-menu, footer
    modules/{modulo}/{recurso}/
      welcome/                 bienvenida por rol
      dashboard/               indicadores del Admin (usuarios, puntos, personal)
      security/users/          usuarios: alta, edición, aprobación, estado, importación
      attention/               front-desks, desk-assignments, tickets, service (atención al socio)
      members/                 socios (members, member-form) e importación
      memberships/plans/       planes con beneficios
      catalogs/                pantalla genérica de los 5 catálogos
    roles/                     roles (módulo de la plantilla, sólo Admin)
    users/change-password/     cambio de contraseña (plantilla)
  shared/
    design-system/             componentes vm-*
    service-proxies/           proxies NSwag generados
    interceptors/              ApiHeaders, Loading, AuthError
    auth/                      permissionGuard, AppRouteGuard, returnUrl seguro
    layout/                    MenuService, LayoutStoreService, DeskSessionStore, body-layout, init de Metronic
    import/                    modal reutilizable de carga masiva
  assets/sass/design-system/   tokens propios (_tokens.scss)
```

Cada componente vive en su carpeta con `.ts`, `.html` y, si tiene estilos, `.scss`. Interfaces y datos que no son componentes van en `models/` del módulo. Imports por alias `@app/*` y `@shared/*`.

## Rutas y permisos

Cada módulo tiene su `{modulo}.routes.ts`, cargado con `loadChildren` desde `app-routing.module.ts` bajo `/app`. Las rutas llevan `canMatch` + `canActivate: [permissionGuard]` y `data: { permission: 'Pages....' }`. El guard manda al login (con `returnUrl`) si no hay sesión y a la bienvenida si falta el permiso.

| Ruta | Permiso | Rol |
|---|---|---|
| `/app/welcome` | (autenticado) | Todos |
| `/app/dashboard` | `Pages.Dashboard` | Admin |
| `/app/security/users` | `Pages.Security.Users` | Admin, Supervisor |
| `/app/security/roles` | `Pages.Security.Roles` | Admin |
| `/app/attention/front-desks` | `Pages.Attention.FrontDesks` | Admin |
| `/app/attention/desk-assignments` | `Pages.Attention.DeskAssignments` | Supervisor |
| `/app/attention/tickets` | `Pages.Attention.Tickets` | Supervisor |
| `/app/attention/service` | `Pages.Attention.Attentions` | Asesor |
| `/app/members` | `Pages.Members.Members` | Asesor |
| `/app/memberships/plans` | `Pages.Memberships.Plans` | Admin |
| `/app/catalogs/{user-statuses, attention-types, attention-statuses, membership-statuses, payment-methods}` | `Pages.{Modulo}.{Catalogo}` | Admin |
| `/app/design-system` | `Pages.Security.Roles` | Admin (catálogo vivo del design system) |

El menú lateral no está en el código: `MenuService` lo pide al API (`Menu`, función `fn_menu_by_user`) según el rol. El título del header sale del ítem de menú activo.

## Comunicación con el API

- **Proxies NSwag** en `src/shared/service-proxies/service-proxies.ts`. No se edita a mano. Con la API arriba en `https://localhost:44311`, regenerar con `nswag/refresh.bat` (usa `nswag/service.config.nswag`) y registrar los proxies nuevos en `service-proxy.module.ts`.
- `HttpClient` directo sólo para la carga masiva (`/api/import/*`).
- `AbpHttpInterceptor` adjunta el JWT. `ApiHeadersInterceptor` agrega `X-Correlation-Id`, `X-Client-App` y `Accept-Language: es-EC`. `LoadingInterceptor` alimenta la barra de carga global; `AuthErrorInterceptor` centraliza el 401 (login con `returnUrl`) y el 403.

## Design system `vm-*`

En `src/shared/design-system/`, exportado por `@shared/design-system` (el arreglo `VM_DESIGN_SYSTEM` reúne casi todos para `imports: [...]`; `vm-file-upload`, `vm-import-result` y `vm-reason-dialog` se importan aparte). Catálogo vivo en `/app/design-system`. Convenciones y API: [`.claude/skills/design-system/SKILL.md`](../.claude/skills/design-system/SKILL.md) y [`docs/design/design-system.md`](../docs/design/design-system.md).

| Grupo | Componentes |
|---|---|
| Listados | `vm-data-grid`, `vm-pagination`, `vm-page-toolbar`, `vm-empty-state` |
| Formularios | `vm-form-field`, `vm-input`, `vm-select`, `vm-date`, `vm-switch`, `vm-password-requirements`, `VmValidators` |
| Estado y KPI | `vm-status-badge`, `vm-stat-card`, `vm-loading-bar`, directiva `vmBusy` |
| Modales y avisos | `vm-modal-header`, `vm-modal-footer`, `VmConfirmService`, `VmNotifyService` |
| Atención (F4) | `vm-desk-session-badge` (sesión de punto en el header), `vm-desk-card` (punto en el tablero de asignación), `vm-ticket-code` (código de turno), `vm-stepper` (pasos de la atención), `vm-option-card` (tarjeta seleccionable), `vm-reason-dialog` (motivo de anulación o rechazo, vía `VmReasonDialogService`) |
| Catálogos (F4) | `vm-catalog-page` (pantalla genérica de catálogo), `vm-catalog-edit-modal` (alta y edición) |
| Carga masiva (F5) | `vm-file-upload` (arrastrar o elegir `.xlsx`/`.csv`), `vm-import-result` (resumen y errores por fila con descarga CSV) |
| Gráficos (F5) | `vm-chart`, wrapper de ng-apexcharts. Se importa desde `@shared/design-system/chart`, no desde el barril, para no cargar apexcharts en el chunk compartido |
| Pipes | `vmInstant` (instante en hora de Guayaquil), `vmBusinessDate` (`yyyy-MM-dd` → `dd/MM/yyyy`), `vmMoney` (`$ 35.00`) |

Un patrón que aparece en 2 o más pantallas, o que es grid, input, upload, badge, KPI, gráfico, modal o validador, se crea primero en el design system.

## Docker

`Dockerfile` compila la SPA en una imagen Node y la sirve con nginx, que también hace de proxy hacia la API (`/api`, `/AbpUserConfiguration`, `/swagger`, `/health`, `/signalr`). Ver [`docs/operacion/docker.md`](../docs/operacion/docker.md).
