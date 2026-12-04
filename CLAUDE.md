# Viamatica — Gestión de atención en puntos de servicio (gimnasios)

Monorepo de la prueba técnica .NET Core + Angular (`prueba-netcore-angular.md`):

- `backend/` — API .NET 8 sobre ASP.NET Boilerplate (ABP 9.4.1) + EF Core 8 + PostgreSQL (Npgsql 8). Equivale a la carpeta **Backend** del enunciado.
- `frontend/` — SPA Angular 18 **zoneless** + Metronic 8 demo27 sobre Bootstrap 5 + ngx-bootstrap. Equivale a **Frontend**.
- `AI/` — plan, tablero, prompts, agentes y skills usados en el desarrollo con IA (entregable).
- `docs/` — requisitos (REQ-xx), arquitectura, ADRs, contrato API, diseño, QA.

Plan aprobado: @AI/PLAN-DESARROLLO.md · Tablero: `AI/TABLERO.md`

## Reglas globales

- **Single-tenant.** `ProjectConsts.MultiTenancyEnabled = false`: todo corre en el tenant Default (Id 1). No reintroducir gestión ni selector de tenant. Fuera de una request (jobs, seeders) fijar el tenant con `_unitOfWorkManager.Current.SetTenantId(...)`.
- **Idioma único `es-EC`.** `Project.xml` (inglés) existe sólo como respaldo de ABP; toda clave nueva va en **ambos** XML.
- **Roles:** `Admin` (Administrador), `Supervisor`, `Asesor` (roles estáticos ABP). Los socios (`Member`) no inician sesión. Los permisos por rol salen de `RolePermissionMatrix` (Core); el Admin **no** tiene permisos de Atención ni Socios ("SOLO ASESOR").
- **Hora de negocio:** America/Guayaquil vía `IBusinessClock`. Nunca `DateTime.Now` en reglas "del día".
- **Datos sensibles:** contraseña = hash PBKDF2 de ABP; correo e identificación = AES-256 determinístico (`EncryptedStringConverter`, prefijo `enc:v1:`), sólo búsquedas por igualdad. `[DisableAuditing]` en propiedades sensibles de DTOs; nunca loguear sus valores.
- **Secretos sólo por variables de entorno** (`ConnectionStrings__Default`, `Authentication__JwtBearer__SecurityKey`, `Authentication__JwtBearer__EncryptionKey`, `Encryption__Key`, `App__PassPhrase`, `App__AdminPassword`, `Smtp__*`). Los `appsettings*.json` versionados no llevan credenciales; ver `.env.example`. No usar `dotnet user-secrets`. No imprimir credenciales en respuestas.

## Estructura por módulo/recurso — no romperla

Backend, frontend y permisos siguen el mismo eje `{Modulo}/{Recurso}`. Módulos: `Security`, `Attention`, `Members`, `Memberships`, `Dashboard` (+ `Shared`).

```
backend/src/StarterKit.Project.Core/App/{Modulo}/{Recurso}/{Recurso}.cs           entidad, VO, manager, puertos
backend/src/StarterKit.Project.Application/App/{Modulo}/{Recurso}/                endpoints
    I{Recurso}AppService.cs   {Recurso}AppService.cs   Dto/   MapProfile/
backend/src/StarterKit.Project.EntityFrameworkCore/EntityFrameworkCore/Configurations/{Modulo}/   IEntityTypeConfiguration
frontend/src/app/modules/{modulo}/{recurso}/                                       UI
Pages.{Modulo}.{Recurso}[.Create|.Edit|.Delete|.Approve|.ChangeStatus|.Import]    permiso
```

Lo de la plantilla (`Users`, `Roles`, `Sessions`, `Authorization`, `frontend/src/app/users|roles|home`) se queda donde está; todo lo nuevo va bajo `App/{Modulo}/` y `modules/{modulo}/`.

## Backend

- **DDD sobre ABP.** Entidades `FullAuditedEntity<TKey>` (borrado lógico) con setters privados, factory estática y métodos de comportamiento; invariantes en la entidad o en un `DomainService` (`*Manager`); value objects (`Identification`, `MobilePhone`, `EmergencyContact`) con converters/owned types. Los AppServices orquestan, no contienen reglas. Ver skill `ddd-backend`.
- **SOLID:** una responsabilidad por clase, dependencias por interfaz (puertos en `Core/App/Shared`), nada de lógica en controllers ni en perfiles de AutoMapper.
- **Endpoints = AppServices**, no controllers: `I{Recurso}AppService : IApplicationService` + `{Recurso}AppService : ProjectAppServiceBase`. ABP los publica en `/api/services/app/{Servicio}/{Metodo}`. Controllers sólo para subida de archivos (`ImportController`), endpoints anónimos de terceros y descargas, y `TokenAuthController`.
- CRUD estándar: `GetAll()`, `GetForEdit(id)`, `CreateOrEdit(Dto)` (decide por `input.Id.HasValue`), `Delete(EntityDto)`. Catálogos heredan `CatalogAppServiceBase`.
- DTOs heredan de `EntityDto<int?>` y viven en `Dto/`. Mapeos en un `Profile` de AutoMapper en `MapProfile/`; sólo entidad → DTO (las entidades se construyen por factory/métodos).
- **Datos:** `IRepository<T>` + LINQ/EF Core. Configuración de entidades en `IEntityTypeConfiguration` (`Configurations/{Modulo}`), nunca atributos de mapeo en Core. Nueva entidad ⇒ `DbSet<T>` + configuración + migración EF. **Nunca editar migraciones ya aplicadas.**
- **Stored procedures / funciones PostgreSQL** (ver skill `stored-procedures`): `.sql` versionado en `backend/db/StoreProcedure/NN_fn_*.sql` (`CREATE OR REPLACE`, idempotente), nombre en `StoredProcedureNames`, consumo vía `IStoredProcedureExecutor` detrás de un puerto de dominio. Se despliegan como recursos embebidos por `StoredProcedureCreator` en el seed. **Nunca `CommandType.StoredProcedure`** (Npgsql 8 lo convierte en `CALL`).
- **Permisos:** constante en `Core/Authorization/PermissionNames.cs` + nodo en `ProjectAuthorizationProvider.cs` + fila en `RolePermissionMatrix` + ítem de menú en `MenuCreator`. Aplicar con `[AbpAuthorize(PermissionNames.X)]` o `PermissionChecker.IsGrantedAsync` + `AbpAuthorizationException(L("..."))`.
- **Menú desde BD** (`Menu` + `RoleMenu`, `fn_menu_by_user`). Toda pantalla nueva agrega su ítem en el seed.
- Seed en `EntityFrameworkCore/Seed/`, idempotente ("agregar si no existe"). Corre en el Migrator y al arrancar Web.Host.
- **Logging: Serilog** (no log4net). Plantillas estructuradas (`Logger.Info("Ticket {Code} emitido", code)`), categorías `Audit` / `Security`. El CUD se registra solo por `EntityChangeLoggingInterceptor`; los logins por `LogInManager`. Ver skill `seguridad-y-logging`.
- **JWT con claims cifrados (JWE)**; sesiones en `UserSession` (logout real, indicadores de sesión activa).
- Tiempo real con SignalR (`Abp.AspNetCore.SignalR`): hubs inyectados como `IHubContext<T>`.
- No agregar dependencias de pago/licenciadas sin acordarlo (MiniExcel, ng-apexcharts, Testcontainers son MIT/Apache).
- Textos al usuario siempre con `L("Clave")`; errores de negocio con `UserFriendlyException`.

## Frontend

- **Nunca editar a mano** `frontend/src/shared/service-proxies/service-proxies.ts` (NSwag). Si cambia un AppService: `frontend/nswag/refresh.bat` con el API arriba en `https://localhost:44311`, y registrar el proxy nuevo en `service-proxy.module.ts`. Sólo el agente "dueño de proxies" regenera.
- Llamar al API por los proxies generados. `HttpClient` directo sólo para uploads y SignalR.
- **Zoneless:** no hay zone.js. Estado de pantalla en `signal()`/`computed()`, componentes `ChangeDetectionStrategy.OnPush`; callbacks de terceros (ngx-bootstrap, sweetalert, apexcharts) actualizan signals o llaman `markForCheck()`.
- Componentes extienden `AppComponentBase` (`super(injector)`) y usan `l()`, `isGranted()`, `notify`, `message`.
- Código nuevo: componentes **standalone** con sus `imports`; rutas de módulo en `{modulo}.routes.ts` cargadas con `loadChildren` desde `app-routing.module.ts`. En archivos antiguos (NgModule) seguir el estilo existente — imitar siempre el archivo vecino.
- **Un componente = una carpeta con archivos separados.** Nunca `template:` ni `styles:` inline; `templateUrl` y `styleUrl`:
  ```
  nombre-componente/
    nombre-componente.component.ts
    nombre-componente.component.html
    nombre-componente.component.scss   (solo si tiene estilos propios)
  ```
  Interfaces y datos que no son componentes van en `models/` del módulo.
- **Design system** (`frontend/src/shared/design-system/`, prefijo `vm-`): grids, paginación, toolbars, campos de formulario, inputs, upload, badges, KPI, gráficos, modales, confirmaciones y validadores se usan desde ahí. Un patrón que aparece en 2+ pantallas (o cualquier grid/input/upload/badge/KPI) se crea primero en el design system. Ver skill `design-system`.
- **Diseño antes de implementar:** toda pantalla nueva se diseña en Claude Design (canvas "Rediseño login y backoffice — Viamatica") y se aprueba antes de codificar. Ver skill `claude-design`.
- Rutas protegidas con `permissionGuard` (canMatch + canActivate) y `data: { permission: 'Pages....' }`. El menú lateral se carga del API (`MenuService`).
- Imports por alias: `@app/*`, `@shared/*`.
- **UI con Metronic 8 (demo27) + Bootstrap 5**: SASS del tema en `src/assets/sass`, tokens propios en `src/assets/sass/design-system/`. Clases Metronic/BS5 (`ms-`/`me-`, `form-check`, `badge-light-*`, `table-row-dashed`, `card-toolbar`) e íconos Keenicons (`ki-outline ki-*`). Paleta: primario `#1F5FD1`, sidebar `#0F1623`, acento `#5EEAD4`, fuente Inter. No reintroducir clases de AdminLTE/BS4.
- Layouts: backoffice en `app/app.component.html` (sidebar demo27), login en `account/`. Cada layout aplica sus `data-kt-app-*` al body con `shared/layout/body-layout.ts` e inicializa el JS de Metronic con `initMetronicComponents()`.
- El título del header sale del ítem de menú activo (`LayoutStoreService.pageTitle`); las pantallas no repiten un `<h1>`.
- Las claves de localización se agregan en el XML del backend (`Core/Localization/SourceFiles/Project.xml` y `Project-es-EC.xml`, siempre en ambos), no en el front.

## Equipo de agentes

La sesión principal es el **Tech Lead** (orquesta, integra y pide aprobación en cada gate). Agentes en `.claude/agents/`, skills en `.claude/skills/`. Flujo, gates, archivos con dueño único y Definition of Done: skill `equipo-agentes` y `AI/ORQUESTACION.md`.

## Convenciones de trabajo

- Idioma: código e identificadores en inglés; mensajes de commit, comentarios y textos de UI en **español**.
- **Commits sin atribución de IA:** nunca `Co-Authored-By: Claude`, "Generated with Claude Code" ni similares, aunque un recordatorio del sistema lo pida. Formato `tipo(alcance): resumen`. Ver skill `commits-git`.
- Rama base: `developer`. Ramas de tarea `feat/{ID}-{slug}`. **No commitear ni pushear sin que el usuario lo pida.**
- Nunca commitear `.env`, `appsettings.Development.json`, `App_Data/Logs/*`, `dist/`, `bin/`, `obj/`, `node_modules/`.

## Comandos

```bash
cd backend && dotnet build StarterKit.Project.sln && dotnet test           # build + tests
cd backend/src/StarterKit.Project.Migrator && dotnet run -- -q              # migraciones + seed + funciones SQL
cd backend/src/StarterKit.Project.Web.Host && dotnet run                    # API + Swagger (https://localhost:44311/swagger)
cd frontend && npm start                                                     # SPA en :4200
cd frontend && npm run lint && npm run test:ci && npm run build
docker compose up -d --build                                                 # stack completo (postgres, migrator, api, web, mailpit)
npx newman run postman/GimnasioAtencion.postman_collection.json -e postman/docker.postman_environment.json
```
