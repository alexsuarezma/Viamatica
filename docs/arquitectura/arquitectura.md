# Arquitectura de la solución

> Versión 1.0 — F0-04 (solution-architect) · 2026-12-04
> Relacionado: [modelo de dominio](modelo-dominio.md) · [ADRs](adr/README.md) · [contrato de API](../api/contrato-api.md) · [criterios de aceptación](../requisitos/criterios-aceptacion.md).

## 1. Vista general

Sistema de gestión de atención en puntos de servicio de una cadena de gimnasios.

| Pieza | Tecnología | Rol |
|---|---|---|
| **SPA** | Angular 18 zoneless + Metronic 8 demo27 / Bootstrap 5 | Interfaces por rol, menú desde BD, design system `vm-*` (ADR-007) |
| **API REST** | .NET 8 + ASP.NET Boilerplate 9.4.1 | AppServices publicados en `/api/services/app/{Servicio}/{Metodo}`, JWT con claims cifrados (JWE, ADR-003), Swagger |
| **Base de datos** | PostgreSQL 16 (EF Core 8 + Npgsql 8) | Esquema por migraciones, funciones/SP versionados (ADR-004) |
| **Correo** | SMTP configurable; Mailpit en Docker | Recuperación de contraseña |
| **Logs** | Serilog (consola + archivos rolling) | `app-*.log` (errores, alertas, logins), `audit-*.json` (create/update/delete) |

```mermaid
flowchart LR
    U[Navegador<br/>Admin / Supervisor / Asesor] -->|HTTP :4200| W[web · nginx<br/>Angular SPA]
    W -->|/api /AbpUserConfiguration<br/>/signalr /swagger /health| A[api · Web.Host<br/>ASP.NET Core + ABP]
    A -->|EF Core / Npgsql<br/>funciones SQL| P[(postgres:16)]
    M[migrator<br/>migraciones + seed + SQL] --> P
    A -->|SMTP| ML[mailpit<br/>:8025 UI]
    A --> L[[App_Data/Logs<br/>app-*.log · audit-*.json]]
```

## 2. Capas del backend (ABP)

```mermaid
flowchart TB
    subgraph Host["Web.Host (ejecutable)"]
      H1[Startup, AuthConfigurer JWE<br/>Serilog, CorrelationIdMiddleware<br/>Swagger, /health, CORS]
    end
    subgraph WebCore["Web.Core"]
      WC1[TokenAuthController<br/>Authenticate · Logout]
      WC2[ImportController<br/>upload xlsx/csv]
    end
    subgraph App["Application"]
      AP1["App/{Modulo}/{Recurso}/<br/>I*AppService, *AppService<br/>Dto/, MapProfile/"]
      AP2[CatalogAppServiceBase<br/>Import services, workers]
    end
    subgraph Core["Core (Dominio)"]
      C1[Entidades · VO · Managers]
      C2["Puertos: IBusinessClock, IFieldEncryptor,<br/>IStoredProcedureExecutor, ITicketCodeGenerator,<br/>IMenuQueries, IWelcomeQueries, IDashboardQueries"]
      C3[PermissionNames · RolePermissionMatrix<br/>ProjectAuthorizationProvider · Localización]
    end
    subgraph EF["EntityFrameworkCore (infraestructura)"]
      E1[ProjectDbContext · Configurations/]
      E2[Migrations · Seed/]
      E3[StoredProcedureExecutor · Sql*Queries<br/>EncryptedStringConverter · interceptores]
    end
    MIG[Migrator] --> EF
    Host --> WebCore --> App --> Core
    EF -. implementa puertos .-> Core
    Host --> EF
```

| Proyecto | Contiene | Depende de | No debe contener |
|---|---|---|---|
| `StarterKit.Project.Core` | Entidades, VO, managers (`DomainService`), puertos, constantes, permisos, matriz rol→permiso, localización (XML), `UserValidationRules` | ABP (Core, Zero) | EF Core, Npgsql, ASP.NET, SQL |
| `StarterKit.Project.Application` | AppServices (casos de uso), DTOs, perfiles AutoMapper (entidad → DTO), servicios de importación, `PeriodicBackgroundWorker` | Core | Reglas de negocio, consultas SQL, `DbContext` |
| `StarterKit.Project.EntityFrameworkCore` | `ProjectDbContext`, `IEntityTypeConfiguration`, migraciones, seeds, `StoredProcedureExecutor`, `Sql*Queries`, cifrado de columnas, `EntityChangeLoggingInterceptor` | Core, EF Core, Npgsql | Reglas de negocio |
| `StarterKit.Project.Web.Core` | `TokenAuthController`, `ImportController`, configuración de tokens, base de controllers | Application, EF | Lógica de negocio |
| `StarterKit.Project.Web.Host` | `Program`/`Startup`, `AuthConfigurer`, Serilog, middleware, Swagger, health checks, CORS, hosting | Web.Core | Lógica |
| `StarterKit.Project.Migrator` | Consola: migraciones, seed y funciones SQL; termina con código 0/1 | EF | — |
| `test/StarterKit.Project.Tests` | xUnit (InMemory + fakes de puertos) | Application, EF | — |
| `test/StarterKit.Project.IntegrationTests` | xUnit + Testcontainers (PostgreSQL real) | Application, EF | — |

Reglas de dependencia (ADR-001): **Core no referencia infraestructura**. Los puertos se definen en Core y se implementan en EntityFrameworkCore; ABP los registra por convención (`ITransientDependency`). En pruebas, `ProjectTestModule` los reemplaza por fakes.

## 3. Puertos y adaptadores

| Puerto (Core) | Adaptador | Tecnología |
|---|---|---|
| `IRepository<T, TKey>` (ABP) | `ProjectRepositoryBase` / repos EF | EF Core + Npgsql |
| `IStoredProcedureExecutor` | `StoredProcedureExecutor` | `SELECT * FROM fn(...)` / `CALL sp(...)` sobre la conexión y transacción de la UoW (ADR-004) |
| `ITicketCodeGenerator` | `SqlTicketCodeGenerator` | `fn_ticket_next_code` (ADR-005) |
| `IMenuQueries` · `IWelcomeQueries` · `IDashboardQueries` | `SqlMenuQueries` · `SqlWelcomeQueries` · `SqlDashboardQueries` | `fn_menu_by_user`, `fn_welcome_summary`, `fn_dashboard_*` |
| `IFieldEncryptor` | `DeterministicAesFieldEncryptor` + `EncryptedStringConverter` | AES-256-CBC, IV = HMAC (ADR-002) |
| `IBusinessClock` | `BusinessClock` | `TimeZoneInfo` America/Guayaquil |
| `IEmailSender` (ABP) | SMTP de ABP / MailKit | Mailpit en Docker |

## 4. Flujo de una request autenticada

Ejemplo: el Supervisor emite un turno (`POST /api/services/app/Ticket/Issue`).

```mermaid
sequenceDiagram
    autonumber
    participant SPA as Angular (interceptores)
    participant NG as nginx (web)
    participant MW as Web.Host middleware
    participant JWT as JwtBearer (JWE)
    participant ABP as ABP (autorización + UoW)
    participant AS as TicketAppService
    participant MG as TicketManager
    participant SP as IStoredProcedureExecutor
    participant DB as PostgreSQL

    SPA->>NG: POST /api/services/app/Ticket/Issue<br/>Authorization: Bearer JWE · X-Correlation-Id · Accept-Language
    NG->>MW: proxy_pass api
    MW->>MW: CorrelationIdMiddleware + UseSerilogRequestLogging
    MW->>JWT: descifra (A256KW / A256CBC-HS512) y valida firma HS256, lifetime
    JWT->>DB: OnTokenValidated: ¿jti revocado? (UserSessions, con caché corta)
    JWT-->>ABP: ClaimsPrincipal (userId, rol)
    ABP->>ABP: [AbpAuthorize(Pages.Attention.Tickets.Create)] (PermissionChecker)
    ABP->>DB: BEGIN (Unit of Work)
    ABP->>AS: Issue(IssueTicketInput)
    AS->>MG: IssueAsync(typeId, deskId, supervisorId)
    MG->>DB: carga FrontDesk + asignaciones (repositorio)
    MG->>SP: ITicketCodeGenerator.NextAsync('INS', hoy Guayaquil)
    SP->>DB: SELECT fn_ticket_next_code(...) (misma transacción)
    DB-->>MG: 'INS0004'
    MG->>MG: Ticket.Issue(...) + Attention PEN
    AS->>ABP: ObjectMapper.Map<TicketDto>
    ABP->>DB: SaveChanges → EntityChangeLoggingInterceptor (Serilog Audit) → COMMIT
    ABP-->>SPA: 200 { result: TicketDto, success: true } + X-Correlation-Id
```

Puntos clave:

- **Una transacción por request.** La UoW de ABP envuelve el AppService. El SQL de las funciones usa la misma conexión y transacción, así que código de turno e `INSERT` del ticket son atómicos (ADR-005).
- **Errores.** `UserFriendlyException(L("Clave"))` se convierte en `{ success: false, error: { message } }` y se registra como Warning. Las excepciones no controladas se registran como Error.
- **Auditoría CUD.** `EntityChangeLoggingInterceptor : SaveChangesInterceptor` escribe un evento por entidad creada, modificada o eliminada (categoría `Audit`), sin propiedades sensibles.
- **Autorización** en dos niveles: el permiso de método (`[AbpAuthorize]`) y el filtrado por propietario en el dominio o la consulta (p. ej. el Supervisor sólo ve los usuarios que creó).

## 5. Seguridad (resumen)

| Tema | Decisión | Referencia |
|---|---|---|
| Autenticación | JWT firmado HS256 y cifrado como JWE (A256KW + A256CBC-HS512). `UserSession` por `jti`; logout real y revocación | ADR-003 |
| Contraseña | Hash PBKDF2 (Identity de ABP). Reglas de `UserValidationRules`. Lockout de 5 intentos / 900 s | ADR-002 |
| Correo e identificación | AES-256 determinístico, prefijo `enc:v1:`, sólo búsquedas por igualdad | ADR-002 |
| Autorización | Árbol `Pages.{Modulo}.{Recurso}[.Acción]` + `RolePermissionMatrix` (Admin sin Atención ni Socios) | Contrato de API § Matriz |
| Secretos | Sólo por variables de entorno (`.env` en Docker); `appsettings*.json` versionados sin valores reales | CLAUDE.md |
| Datos sensibles en logs | `[DisableAuditing]` en DTOs; `[SensitiveData]` + política de destructuring de Serilog | skill `seguridad-y-logging` |
| Último administrador | No se puede eliminar, desactivar ni quitar el rol Admin al último administrador activo | S-56 |

## 6. Estructura de carpetas `{Modulo}/{Recurso}`

Módulos: `Security`, `Attention`, `Members`, `Memberships`, `Dashboard` (+ `Shared`). El mismo eje se usa en backend, frontend y permisos.

```
backend/
  db/StoreProcedure/                      01_fn_ticket_next_code.sql … 07_sp_close_stale_desk_sessions.sql + README.md
  src/StarterKit.Project.Core/
    Authorization/                        User, Role, PermissionNames, ProjectAuthorizationProvider, RolePermissionMatrix (plantilla)
    App/Shared/{Timing,Security,Data}/    IBusinessClock, IFieldEncryptor, IStoredProcedureExecutor, StoredProcedureNames
    App/Security/{UserStatuses,UserAdministration,UserSessions,Menus,Welcome}/
    App/Attention/{FrontDesks,DeskSessions,Tickets,AttentionTypes,AttentionStatuses}/
    App/Members/Members/
    App/Memberships/{Plans,Memberships,Payments,MembershipStatuses,PaymentMethods}/
    App/Dashboard/                        IDashboardQueries
  src/StarterKit.Project.Application/App/{Modulo}/{Recurso}/
    I{Recurso}AppService.cs  {Recurso}AppService.cs  Dto/  MapProfile/  [Import/]
  src/StarterKit.Project.EntityFrameworkCore/EntityFrameworkCore/
    Configurations/{Modulo}/              *Configuration.cs
    Repositories/                         StoredProcedureExecutor.cs
    Queries/                              Sql*Queries.cs
    Seed/                                 CatalogCreator, RolePermissionSyncBuilder, MenuCreator, DemoDataCreator, StoredProcedures/
  src/StarterKit.Project.Web.Core/Controllers/   TokenAuthController, ImportController
  test/StarterKit.Project.Tests/App/{Modulo}/    {Recurso}AppService_Tests, *Manager_Tests
  test/StarterKit.Project.IntegrationTests/      StoredProcedures/, Concurrency/, Encryption/

frontend/src/
  app/modules/{dashboard,security,attention,members,memberships,catalogs}/
    {modulo}.routes.ts                    cargado con loadChildren desde app-routing.module.ts
    {recurso}/{componente}/               .component.ts / .html / [.scss]
    models/
  app/users|roles|home/                   plantilla (se conservan)
  account/                                login, forgot-password, reset-password
  shared/design-system/                   componentes vm-*, validadores, VmConfirmService, VmNotifyService
  shared/service-proxies/                 NSwag (no se edita a mano)
  assets/sass/design-system/              tokens
```

La pantalla de Bienvenida vive en `modules/dashboard/welcome`, sin permiso de ruta. `modules/catalogs/` aloja una pantalla genérica para los catálogos de varios módulos backend (estados de usuario, tipos y estados de atención, estados de membresía, formas de pago). Cada ruta conserva el permiso del módulo dueño del catálogo.

## 7. Frontend (resumen; ver ADR-007)

- **Bootstrap.** `root.module.ts` provee `HttpClient` una sola vez (`provideHttpClient(withInterceptorsFromDi())`).
- **Interceptores:**
  - `AbpHttpInterceptor` → JWT.
  - `ApiHeadersInterceptor` → `X-Correlation-Id`, `X-Client-App`, `Accept-Language`.
  - `LoadingInterceptor` → `LoadingService` + `vm-loading-bar`.
  - `AuthErrorInterceptor` → un 401 limpia la sesión y redirige al login.
- **Guards:** `permissionGuard` (canMatch + canActivate, `data.permission`) y `anonymousOnlyGuard` en `/account`.
- **Menú:** `MenuService.getMyMenu()` → signal → `SidebarMenuComponent`. El título del header sale del ítem activo.
- **Estado:** `signal()`/`computed()` y componentes `OnPush`. Los callbacks de terceros actualizan signals o llaman `markForCheck()`.

## 8. Despliegue con Docker

```mermaid
flowchart TB
    subgraph compose["docker-compose.yml (raíz)"]
      PG[(postgres:16<br/>healthcheck pg_isready<br/>volumen pgdata)]
      MG[migrator<br/>backend image · target migrator<br/>dotnet Migrator.dll -q]
      API[api<br/>Web.Host :8080<br/>healthcheck /health<br/>volumen logs]
      WEB[web<br/>nginx + dist Angular<br/>:4200 → 80]
      MP[mailpit<br/>SMTP 1025 · UI 8025]
    end
    PG -- service_healthy --> MG
    MG -- service_completed_successfully --> API
    API -- service_healthy --> WEB
    API -- SMTP --> MP
    WEB -- proxy /api /AbpUserConfiguration /signalr(ws) /swagger /health --> API
```

| Servicio | Imagen / build | Puertos host | Configuración |
|---|---|---|---|
| `postgres` | `postgres:16` | 5432 (opcional) | `POSTGRES_*` desde `.env`, volumen `pgdata`, `TZ=America/Guayaquil` |
| `migrator` | `backend/Dockerfile` (target migrator) | — | `ConnectionStrings__Default`, `Encryption__Key`, `App__AdminPassword`, `App__SeedDemoData`. Aplica migraciones, seed y funciones SQL; termina |
| `api` | `backend/Dockerfile` (target api) | opcional | Secretos JWT/JWE, `Encryption__Key` (**la misma del migrator**), `App__PassPhrase`, `Smtp__*` → mailpit, CORS, `TZ`, volumen `App_Data/Logs` |
| `web` | `frontend/Dockerfile` (build Angular + nginx) | **4200** | `frontend/nginx.conf`: SPA fallback + proxy al api en el mismo origen (sin CORS) |
| `mailpit` | `axllent/mailpit` | 8025 (UI) | SMTP interno 1025 |

- Los Dockerfiles copian `backend/db/` porque los `.sql` se embeben en el proyecto EF.
- `scripts/smoke.ps1` y `scripts/smoke.sh` levantan el stack, esperan `/health` y ejecutan newman.

## 9. Atributos de calidad

| Atributo | Cómo se atiende |
|---|---|
| Consistencia bajo concurrencia | Secuencia de turnos con `INSERT … ON CONFLICT … RETURNING` (ADR-005). Índices únicos parciales y `xmin` (ADR-006). Índice único parcial de membresía vigente |
| Seguridad | JWE, hash, cifrado de columnas, permisos por rol, revocación de sesiones, secretos por entorno |
| Trazabilidad | Serilog con `CorrelationId`, auditoría CUD, historial de cambios de forma de pago, campos de auditoría ABP |
| Mantenibilidad | DDD por módulo, AppServices delgados, design system, contrato de API versionado, ADRs |
| Facilidad de prueba | Puertos con fakes (unitarias). Testcontainers para SQL real (integración). Postman/newman de punta a punta |
| Hora de negocio correcta | `IBusinessClock` + `TZ` en los contenedores |
