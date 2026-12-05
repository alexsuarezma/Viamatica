# Plan — Prueba .NET Core + Angular (atención en puntos de servicio de gimnasios)

## Contexto

`prueba-netcore-angular.md` pide construir sobre este repo (ABP 9.4.1 + .NET 8 + PostgreSQL / Angular 18 zoneless + Metronic demo27) un sistema de turnos, socios y membresías con roles Administrador / Supervisor / Asesor, más entregables obligatorios: JWT con claims cifrados, Serilog, ≥1 SP, Docker, Postman, README por proyecto y una carpeta con los skills/prompts de IA.

Hoy el repo es la plantilla ABP casi intacta:
- **Ya existe:** login y backoffice rediseñados, diálogos de usuario/rol y `UserValidationRules`.
- **No existe:** dominio del gimnasio, Serilog, JWE, SP, compose con Postgres, README y Postman.
- **CLAUDE.md desactualizado:** rutas `aspnet-core/`/`angular/`, Banking inexistente, rama `main`.

Objetivo: un plan ejecutable por un **equipo de agentes con roles**, sin dejar ningún punto del enunciado suelto (ver matriz de trazabilidad).

### Decisiones tomadas
| Tema | Decisión |
|---|---|
| Carpetas | Se mantienen `backend/` y `frontend/`; el README explica que equivalen a Backend/Frontend |
| Datos sensibles | Contraseña: hash PBKDF2 de ABP (ADR). Correo + identificación: AES‑256 determinístico vía ValueConverter de EF, clave en variable de entorno |
| Modelos de agentes | Opus para arquitecto y reviewer (y la sesión principal = Tech Lead). Sonnet para devs, DBA, QA, DevOps y UI. Haiku para docs |
| CLAUDE.md | Se actualiza, se saca del .gitignore y se versiona junto con `.claude/agents` y `.claude/skills` |
| Permisos | Matriz rol→permiso estricta: Admin **sin** Atención ni Socios ("SOLO ASESOR") |
| Equipo | 9 agentes. El product‑analyst se fusiona con el arquitecto; QA hace Postman/newman |
| Integración | Proyecto Testcontainers (PostgreSQL real) |
| Limpieza | Ver abajo |

**Limpieza:**
- Se borran Web.Tests, `backend/build`, `backend/docker/ng`, `rename.ps1`, `Core/App/Cash`.
- Se borran `frontend/*.csproj`, `*.sln`, `web.config`, `yarn.lock` y protractor/e2e.
- Se desactiva el auto‑registro.
- `admin/123qwe` se reemplaza por `administrador01` con contraseña desde env.

**Supuestos por defecto** (los registra el arquitecto en `docs/requisitos/supuestos.md`):
- Un asesor tiene un solo punto asignado.
- Ticket 1:N Attention: el ticket lleva código y tipo; las atenciones son los procesos de la visita.
- El estado "cambio de plan" de la membresía es `CPL`.
- La sesión de punto se considera abandonada tras 15 min sin heartbeat.
- La fecha del día se calcula en `America/Guayaquil`.
- Los socios no inician sesión.

---

## 1. Equipo de agentes, skills y carpeta AI

**Orquestador = sesión principal (Tech Lead, Opus).** Los subagentes no pueden lanzar otros subagentes, así que el Tech Lead reparte las tareas, integra (merge) y pide tu aprobación en cada gate.

### `.claude/agents/*.md`
Frontmatter `name / description / tools / model`; el cuerpo indica los skills que deben cargar, los límites de archivos y el formato de reporte.

| Agente | Modelo | Rol | Escribe en |
|---|---|---|---|
| `solution-architect` | opus | Enunciado → criterios REQ‑xx, modelo de dominio, ADRs, contrato API, desglose de tareas | solo `docs/` y CLAUDE.md |
| `ui-designer` | sonnet | Pantallas en Claude Design (canvas existente) + handoff `docs/design/pantallas/*.md` | `docs/design/` |
| `backend-developer` (1‑3 instancias) | sonnet | Entidades, VO, managers, AppServices, DTO, MapProfile, controllers, Serilog/JWE | `backend/src` (no EF) |
| `database-engineer` | sonnet | **Dueño único** de configs EF, DbSets, migraciones, seeds, `.sql`, ejecutor de SP, cifrado | `EntityFrameworkCore/`, `backend/db/` |
| `frontend-developer` (1‑3 instancias; una es "dueña de proxies") | sonnet | Design system, shell, módulos; regenera NSwag | `frontend/src` |
| `qa-engineer` | sonnet | xUnit de AppServices y permisos, Testcontainers, Postman + newman, recorridos por rol | `backend/test`, `postman/`, `docs/qa/` |
| `devops-engineer` | sonnet | Dockerfiles, compose, nginx, env/secretos, sinks de Serilog, smoke | raíz, Dockerfiles |
| `code-reviewer` | opus | Gate de cada tarea: convenciones CLAUDE.md, DDD/SOLID, seguridad, tests | solo lectura (veredicto APROBADO / CAMBIOS REQUERIDOS) |
| `docs-writer` | haiku | READMEs, README de SP, narrativa de AI/ | `*.md` |

**Reporte de handoff** (lo devuelve cada agente):
- Estado: DONE / PARTIAL / BLOCKED.
- Rama, archivos tocados y contratos cambiados (DTO, endpoint, permiso, migración, SP, clave de localización).
- Verificación ejecutada, pendientes y riesgos.

### Flujo de trabajo
- **Tablero:** `AI/TABLERO.md`.
- **Ramas:** `feat/{ID}-{slug}` desde `developer`. Las tareas en paralelo corren en worktrees aislados (`isolation: "worktree"`) y solo el Tech Lead integra, una rama a la vez, recompilando después de cada merge.
- **Archivos críticos con dueño único:**
  - Migraciones y snapshot: DBA.
  - `PermissionNames`, `RolePermissionMatrix` y semilla del menú: se crean completos en F2‑01/F2‑04.
  - XML de localización: bloques por módulo, siempre en ambos archivos.
  - `service-proxies.ts`: solo el dueño de proxies.
- **Gate por fase:**
  1. Build, tests y lint en verde.
  2. Reviewer APROBADO.
  3. QA valida los REQ de la fase.
  4. **Tu aprobación para commit/push** (mensajes en español, sin `Co-Authored-By`; ver skill `commits-git`).
- **Registro de prompts:** hooks en `.claude/settings.json` versionado.
  - `PreToolUse` (matcher Agent) → `AI/scripts/log-agent-prompt.mjs` escribe `AI/prompts/agentes/*.md` y `registro.jsonl`.
  - `UserPromptSubmit` → `AI/prompts/usuario/`.
  - Esta planificación se exporta a `AI/prompts/00-planificacion.md`.
  - Al final, `AI/scripts/sync-ai-folder.mjs` copia los agentes y skills a `AI/agents` y `AI/skills`.

### `.claude/skills/<nombre>/SKILL.md`
En español, con frontmatter `name` + `description` en estilo "úsalo siempre que…".

| Skill | Contenido |
|---|---|
| `claude-design` | Cuándo diseñar; un artboard por pantalla en el canvas "Rediseño login y backoffice — Viamatica"; tokens (#1F5FD1, #0F1623, #5EEAD4, Inter, Keenicons); todos los estados (vacío, carga, error, validación, éxito); aprobación del usuario antes de implementar; plantilla de handoff (layout, componentes `vm-*`, campos y validaciones, claves de localización, endpoints); chequeo de fidelidad |
| `convenciones-proyecto` | CLAUDE.md en checklists: receta backend (entidad → config/migración → permiso + matriz + menú → AppService/DTO/MapProfile → localización ×2 → tests → Postman) y receta frontend (ruta + guard → carpeta ts/html/scss → componentes `vm-*` → proxies → mensajes y loading); lista de "nunca" |
| `equipo-agentes` | Roster, fases y gates, tablero, worktrees, archivos con dueño único, plantilla de reporte, Definition of Done, registro de prompts, escalamiento |
| `design-system` | Catálogo `vm-*` con su API y ejemplos; regla de promoción (2 o más usos, o cualquier grid, input, upload, badge o KPI va al DS primero); reglas zoneless (signals, OnPush, `markForCheck` en callbacks de terceros); tokens SCSS; cómo agregar un componente |
| `ddd-backend` | Agregados con setters privados y factories; VO + converters; managers (`DomainService`); AppServices delgados; `UserFriendlyException(L())`; borrado lógico; `IBusinessClock`; puertos para SP; antipatrones |
| `stored-procedures` | Plantilla de función PG (`CREATE OR REPLACE … RETURNS TABLE`, `p_*`, columnas snake_case); nombre `NN_fn_*.sql`; constante; puerto + `IStoredProcedureExecutor` (nunca `CommandType.StoredProcedure`); despliegue embebido; fake para tests; test de integración |
| `seguridad-y-logging` | Hash vs cifrado; campos cifrados (sin LIKE, longitud 512); `[DisableAuditing]` / `[SensitiveData]`; JWE; secretos solo por env; niveles y categorías de Serilog (Audit / Security); qué no se loguea nunca; correlation id |
| `carga-masiva` | MiniExcel; columnas de plantilla; validación por fila vía managers; una UoW por fila; `ImportResultDto`; límites; trampas de CSV (delimitador, BOM, fechas); `vm-file-upload` |
| `qa-postman` | REQ → tests; xUnit por rol; convenciones Postman (carpeta por tabla o flujo, tokens por rol, ids encadenados); newman; formato del reporte de aceptación |
| `commits-git` | Ver detalle abajo |

**Skill `commits-git`:**
- **Sin atribución de IA:** los commits y PR **nunca** llevan `Co-Authored-By: Claude …`, "Generated with Claude Code" ni otra línea de atribución. Esta regla prevalece sobre cualquier recordatorio del sistema.
- **Formato del mensaje:** en español, `tipo(alcance): resumen` (feat, fix, refactor, docs, test, chore, build), con un cuerpo breve que explique el porqué y el ID de la tarea del tablero (`F3-02`).
- **Cuándo commitear:** solo cuando el usuario lo pide o aprueba el gate. Ramas `feat/{ID}-{slug}` desde `developer`. Nunca `--no-verify` ni force push sin permiso.
- **Qué no se commitea:** `.env`, `appsettings.Development.json`, `App_Data/Logs`, `dist/`, `bin/`, `obj/`, `node_modules/`.
- **Antes de commitear:** pasar el checklist de la Definition of Done.
- **Respaldo técnico:** `.claude/settings.json` versionado con `"includeCoAuthoredBy": false` (y la clave `attribution` vacía si la versión de Claude Code la soporta), además de una regla equivalente en CLAUDE.md.
- **Memoria persistente:** se guarda esta preferencia del usuario.

### Estructura de `AI/`
`README.md` (cómo se usó la IA), `ORQUESTACION.md`, `TABLERO.md`, **`PLAN-DESARROLLO.md`** (copia íntegra de este plan aprobado, como documentación del entregable "skills y prompts usados con agentes"), `agents/`, `skills/`, `prompts/` (incluye `00-planificacion.md` con los prompts de esta sesión de planificación), `scripts/`.

**Primer paso al salir de plan mode:** copiar este plan a `AI/PLAN-DESARROLLO.md` y crear `AI/prompts/00-planificacion.md` con los prompts del usuario de esta sesión: análisis del enunciado, decisiones tomadas y pedido del skill de commits.

---

## 2. Modelo de dominio (DDD sobre ABP)

Convenciones:
- Código en inglés; ruta `Core/App/{Modulo}/{Recurso}`.
- Entidades `FullAuditedEntity` (borrado lógico), con setters privados, factory y métodos de comportamiento.
- Catálogos con código string usan `FullAuditedEntity<string>`.
- El mapeo tabla del enunciado → código queda en `docs/arquitectura/modelo-dominio.md`.

| Tabla del enunciado | Código |
|---|---|
| rol | Roles ABP estáticos `Admin` (Administrador), `Supervisor`, `Asesor` en `StaticRoleNames`/`AppRoleConfig`; un rol por usuario |
| user | `User` ABP extendido: `Identification` (cifrado, 512), `StatusId`, `ApproverUserId`, `ApprovalTime`, `RejectionReason`, `PasswordResetCodeExpireTime`. Los campos *usercreate/creationdate* se cubren con `CreatorUserId` / `CreationTime`. Métodos `MarkPendingApproval/Approve/Reject/ChangeStatus` |
| userstatus | `Security/UserStatuses/UserStatus` (ACT, PEN, REC, INA, BLO) |
| frontdesk / userdesk | `Attention/FrontDesks/FrontDesk` (agregado, `xmin` como concurrency token, `AssignAdvisor(max=2)`) + hijo `UserDesk` |
| ticket | `Attention/Tickets/Ticket` (Code varchar(7), BusinessDate, IssuedTime, AttentionTypeId, DeskId, SupervisorUserId); único `(BusinessDate, Code)` + check regex |
| attentiontype | `AttentionType` (INS, PAG, CPL, CFP, CAN) |
| attentionstatus | `AttentionStatus` (1 PEN, 2 ATE, 3 FIN, 4 ANU) |
| attention | `Attention` (TicketId, MemberId?, TypeId, StatusId, AdvisorUserId, Start/End). Métodos `Start/IdentifyMember/Complete/Annul` |
| member | `Members/Members/Member`. VO `Identification` (`^\d{10,13}$`), `MobilePhone` (`^09\d{8}$`) y `EmergencyContact` (owned). Identificación única también entre borrados |
| plan / benefit | `Memberships/Plans/Plan` (agregado) + hijo `Benefit` |
| membership | `Membership` (StatusId, PaymentMethodId, Start/EndDate, PreviousMembershipId, Cancellation*). Único parcial: una vigente por socio. Métodos `Enroll/ChangePlan/Cancel/ChangePaymentMethod` |
| membershipstatus | ACT, CPL, REE, CAN, VEN |
| methodpayment | `PaymentMethod` (Efectivo, T. crédito, T. débito, Transferencia, Débito automático) |
| payment | `Payment` (monto > 0; anular = borrado lógico) |

**Entidades de soporte:**
- `UserSession`: jti, expiración, logout. Alimenta el indicador "sesión activa/inactiva" y el logout real.
- `DeskSession`: índice único parcial `(DeskId) WHERE EndTime IS NULL` y `(UserId)`. Garantiza que dos usuarios nunca estén a la vez en el mismo punto.
- `TicketSequence`: PK `(AttentionTypeId, BusinessDate)`.
- `MembershipPaymentMethodChange`: guarda quién y cuándo cambió la forma de pago.
- `Menu` + `RoleMenu`: menú desde la BD según rol.

**Puertos en `Core/App/Shared`:** `IBusinessClock`, `IFieldEncryptor`, `IStoredProcedureExecutor` + `StoredProcedureNames`, `ITicketCodeGenerator`, `IMenuQueries`, `IWelcomeQueries`, `IDashboardQueries`.

### Reglas → dónde se aplican
Siempre en el dominio, con la BD de respaldo y el front como primera línea.
- **`UserAdministrationManager`:**
  - Si el creador tiene permiso `.Approve` (Admin), el usuario queda ACT; si no (Supervisor), queda PEN e inactivo.
  - Aplica `UserValidationRules`.
  - Revisa usuarios duplicados incluyendo los borrados.
- **Identity `PasswordOptions`:** se alinean a 10 caracteres.
- **`Member.Register`:** edad ≥ 16 a la fecha de inscripción (`IBusinessClock`), dirección de 15 a 120 caracteres, teléfono de emergencia distinto al del socio. Respaldo con checks y longitudes en la BD.
- **`TicketManager.IssueAsync`:**
  - Usa `fn_ticket_next_code` dentro de la misma transacción de la UoW.
  - El punto debe estar activo y tener un asesor asignado.
- **`Membership`:**
  - `ChangePlan`: la vigente pasa a REE y se crea una nueva en CPL con la misma EndDate.
  - `Cancel`: estado CAN y EndDate = hoy.
  - `ChangePaymentMethod`: actualiza la vigente y guarda historial con usuario y hora.
- **`FrontDeskManager`:** máximo 2 asesores activos (ACT, rol Asesor) por punto, con respaldo del `xmin`.
- **`DeskSessionManager`:**
  - `OpenAsync` cierra antes las sesiones abandonadas.
  - Cada operación de atención llama a `EnsureActiveAsync`.

### Semillas
En `EntityFrameworkCore/Seed/`, idempotentes:
- `CatalogCreator`.
- `RolePermissionSyncBuilder`: reemplaza el "grant all" y aplica la matriz.
- `administrador01`.
- `MenuCreator`.
- `DemoDataCreator` (`App:SeedDemoData`): supervisor, 2 asesores, 3 puntos, 3 planes con beneficios, 5 socios.
- Lockout: 5 intentos, 900 s.
- `StoredProcedureCreator`.
- `SensitiveDataEncryptionMigrator`.

---

## 3. Stored procedures (adaptado de san32 `StoredProcedureRepository`)

Los `.sql` viven en `backend/db/StoreProcedure/` (es el entregable de scripts) con un `README.md`:
- `01_fn_ticket_next_code(p_attention_type_id, p_business_date) → varchar(7)`. Hace `INSERT … ON CONFLICT DO UPDATE … RETURNING` sobre `TicketSequences` y lanza error si el número pasa de 9999.
- `02_fn_menu_by_user(p_user_id)`: CTE recursivo `UserRoles → RoleMenus` + ancestros.
- `03_fn_welcome_summary(p_user_id, p_business_date)`: alcance según rol (Admin total, Supervisor sus tickets, Asesor sus atenciones).
- `04_fn_dashboard_user_indicators(p_now)`: activos, inactivos, pendientes, bloqueados, con y sin sesión, por rol.
- `05_fn_dashboard_desk_indicators(p_from, p_to)`.
- `06_fn_dashboard_staff_indicators(p_from, p_to)`.
- `07_sp_close_stale_desk_sessions(p_max_idle_minutes)`: PROCEDURE llamado con `CALL` desde un `PeriodicBackgroundWorker`.

**Adaptación del repositorio:**
- `IStoredProcedureExecutor` en Core, agnóstico de proveedor (`DbParam`): `QueryAsync<T>`, `ScalarAsync<T>`, `QueryTableAsync`, `ExecuteScriptAsync`.
- Implementación en `EntityFrameworkCore/EntityFrameworkCore/Repositories/StoredProcedureExecutor.cs`.
- Se une a la transacción de la UoW (`IDbContextProvider` + `CurrentTransaction`) y es todo async.
- Arma texto `SELECT * FROM fn(p_x => @p_x)`. Nunca usa `CommandType.StoredProcedure`, porque Npgsql 8 lo convierte en `CALL`.
- El mapper es case/underscore‑insensitive con conversión de tipos; el timeout sale de `App:CommandTimeout`.

**Despliegue:**
- Los `.sql` se incluyen como `EmbeddedResource` (link) en el proyecto EF.
- `StoredProcedureCreator` los ejecuta en `SeedHelper` vía `NpgsqlCommand` crudo (no `ExecuteSqlRaw`, por las llaves de plpgsql), solo si el proveedor es Npgsql.
- Así corre en el Migrator, en el arranque de Web.Host y en Docker. Los Dockerfiles copian `db/`.

**Tests:** los consumidores van detrás de puertos con fakes en `ProjectTestModule`. Testcontainers cubre el SQL real.

---

## 4. Transversales

**Serilog** (reemplaza log4net):
- Paquetes `Serilog.AspNetCore`, `Settings.Configuration`, `Sinks.Console`/`File`, `Formatting.Compact` y `Castle.Core-Serilog 5.1.1` (`f.LogUsing(new SerilogFactory(Log.Logger))`), en Web.Host y Migrator.
- `UseSerilogRequestLogging` y `CorrelationIdMiddleware` (cabecera `X-Correlation-Id`).
- **Create/update/delete:** `EntityChangeLoggingInterceptor : SaveChangesInterceptor` escribe `audit-*.json` con categoría Audit.
- **Logins:** override de `LogInManager.SaveLoginAttemptAsync` (Information si es éxito, Warning si falla) y logout en `TokenAuthController`.
- **Errores y alertas:**
  - Las excepciones van por ABP.
  - `UserFriendlyException` se registra como Warning.
  - Las alertas de seguridad (lockout, token revocado, conflicto de sesión en el punto, rechazos) van con categoría Security.
- **Datos sensibles:** `[SensitiveData]` y una política de destructuring que los enmascara.

**JWT con claims cifrados (JWE):**
- `TokenAuthController` usa `JsonWebTokenHandler` con `EncryptingCredentials` (A256KW + A256CBC‑HS512) sobre la firma HS256.
- `AuthConfigurer` agrega `TokenDecryptionKey` y `MapInboundClaims=false`.
- La expiración sale de configuración.
- `OnTokenValidated` rechaza jti revocados.
- `Authenticate` crea el `UserSession`; el nuevo endpoint `Logout` cierra la sesión y la del punto y revoca el jti.
- SignalR sigue funcionando con `enc_auth_token`.

**Recuperación de contraseña:**
- `AccountAppService.SendPasswordResetCode` (anónimo; siempre responde OK para no revelar qué correos existen) envía un enlace con código que expira en 30 min.
- `ResetPassword` valida el código y la expiración y aplica las reglas de contraseña.
- SMTP configurable por env; Mailpit en Docker.

**Otros:**
- Swagger con bearer y tags por módulo.
- `/health` con chequeo de Postgres.
- Secretos fuera de los `appsettings` versionados: `.env.example` y `appsettings.Development.example.json`. **Hay que rotar las credenciales que ya están en el commit `0af74fa`.**
- `App:PassPhrase` único por env (corrige la diferencia DEBUG/RELEASE).
- Quitar `LangVersion 7.2` de Web.Core y Web.Host.
- `[DisableAuditing]` en las propiedades sensibles de los DTO.
- Quitar `EmailAddress.Contains` del filtro de usuarios.

**Cifrado de campos:**
- `DeterministicAesFieldEncryptor` (AES‑256‑CBC, IV = HMAC(texto plano), prefijo `enc:v1:`) + `EncryptedStringConverter`.
- Se aplica a `User.EmailAddress`, `NormalizedEmailAddress`, `Identification`, `UserAccounts.EmailAddress` y `UserLoginAttempts.UserNameOrEmailAddress`.

---

## 5. API (AppServices en `Application/App/{Modulo}/{Recurso}`)

- **Base:** `CatalogAppServiceBase` para catálogos (GetAll, GetForEdit, CreateOrEdit, Delete, GetLookup).
- **Permisos:** árbol `Pages.{Modulo}.{Recurso}[.Create|.Edit|.Delete|.Approve|.ChangeStatus|.Import]` + `Pages.Dashboard`. `RolePermissionMatrix` en Core.

**Security:**
- `UserAdministrationAppService`:
  - CRUD.
  - `Approve`, `Reject`, `ChangeStatus`, `Unlock`.
  - `GetPendingApprovals`, `GetAssignableRoles`.
  - El Supervisor solo ve los usuarios que creó.
- `UserStatusAppService`.
- `MenuAppService`: `GetMyMenu` vía SP. El menú se define sólo por seed, sin CRUD (decisión del usuario, 2026-12-05).
- `WelcomeAppService.GetSummary`.
- `UserSessionAppService`: listar y revocar.
- `TokenAuth.Logout`.
- Recuperación de contraseña.
- El `UserAppService` de la plantilla queda restringido a ChangePassword, ResetPassword y ChangeLanguage.

**Attention:**
- `FrontDeskAppService`.
- `DeskAssignmentAppService` (userdesk): `Assign`, desasignar, `GetDeskBoard`.
- `DeskSessionAppService`: `Open`, `Close`, `Heartbeat`, `ForceClose`.
- Catálogos de tipo y estado de atención.
- `TicketAppService`: emitir, reasignar mientras está PEN, anular, `GetTodayBoard`.
- `AttentionAppService`: `GetMyQueue`, `Start`, `IdentifyMember`, `AddProcess`, `Complete`, `Annul`.

**Members:**
- `MemberAppService`: CRUD, `GetByIdentification`, `ChangeStatus`, `GetHistory`.

**Memberships:**
- `PlanAppService` (con beneficios), `BenefitAppService`, `MembershipStatusAppService`, `PaymentMethodAppService`.
- `MembershipAppService`: `Enroll` atómico (socio nuevo o existente + pago inicial), `ChangePlan`, `ChangePaymentMethod`, `Cancel`, `GetPaymentMethodChanges`.
- `PaymentAppService`.

**Dashboard:**
- `DashboardAppService`: `GetUserIndicators`, `GetDeskIndicators(DateRange)`, `GetStaffIndicators(DateRange)`.

**Carga masiva:**
- `ImportController` (Web.Core):
  - `POST api/import/users` y `api/import/members` (IFormFile).
  - `GET …/template?format=xlsx|csv`.
- Lectura con **MiniExcel** (Apache‑2.0): xlsx y csv, máximo 5 MB / 1000 filas.
- Valida fila por fila con los managers y una UoW por fila; responde con `ImportResultDto`.
- Si el archivo no trae contraseña se genera una y se envía el correo de restablecimiento.
- Lo que sube un Supervisor queda en PEN.

---

## 6. Frontend

**Estructura:** `src/app/modules/{dashboard,security,attention,members,memberships,catalogs}/`, con componentes standalone, OnPush y signals, y archivos ts/html/scss separados. `app-routing.module.ts` usa `loadChildren` hacia `{modulo}.routes.ts`, lo que cumple "las rutas llaman a los módulos".

**Guards:**
- `permissionGuard` funcional (canMatch + canActivate) y `anonymousOnlyGuard` en `/account`.
- Corregir `selectBestRoute` y la ruta `update-password` (pasa a `loadComponent`).

**Interceptores** (registrados una sola vez en `root.module.ts` con `provideHttpClient(withInterceptorsFromDi())`; se quita el `HttpClientModule` duplicado de los módulos lazy y de `ServiceProxyModule`):
- `ApiHeadersInterceptor`: `X-Correlation-Id`, `X-Client-App`, `Accept-Language`.
- `LoadingInterceptor`: alimenta `LoadingService` + `vm-loading-bar`.
- `AuthErrorInterceptor`.
- El `AbpHttpInterceptor` sigue adjuntando el JWT.

**Menú desde la BD:** `MenuService` → `getMyMenu()` → signal → `SidebarMenuComponent`; se sigue validando `permissionName` en el cliente.

**Pantallas:**
- **Account:** login con validación previa al envío, `forgot-password`, `reset-password`; se quita `register`.
- **Bienvenida (todos):**
  - Datos del usuario.
  - Turnos atendidos hoy (Admin total / Supervisor los suyos / Asesor los suyos).
  - Supervisor: lista de sus usuarios pendientes de aprobación.
- **Dashboard (Admin):**
  - Filtro de fechas.
  - KPIs: sesión activa / sin sesión / bloqueados / pendientes / inactivos.
  - Gráficos ng‑apexcharts 1.11 por punto.
  - Tablas de asesores y supervisores.
- **Usuarios (Admin completo / Supervisor crea y ve los suyos):** grid, editar, estado, aprobar/rechazar, desbloquear, carga masiva.
- **Puntos de atención (Admin):** CRUD.
- **Asignación de asesores (Supervisor):** tablero de puntos con máximo 2 asesores.
- **Turnos (Supervisor):** emitir turno (tipo + punto) mostrando el código generado; tablero del día.
- **Atención al socio (Asesor), en pasos:**
  1. Abrir sesión en el punto.
  2. Cola de turnos → tomar turno.
  3. Buscar socio por identificación o registrarlo.
  4. Panel del proceso (INS, PAG, CPL, CFP, CAN) + "agregar otro proceso".
  5. Finalizar o marcar "no se presentó".
- **Socios (Asesor):** grid, editar, estado, historial, carga masiva.
- **Planes y catálogos (Admin).**

**Design system** (`src/shared/design-system/`, prefijo `vm-`, documentado en `docs/design/design-system.md`):
- **Tokens:** `assets/sass/design-system/_tokens.scss`.
- **Componentes:**
  - Listados: `vm-data-grid` (paginación y orden en servidor, estados vacío/carga/error, slot de acciones), `vm-pagination`, `vm-page-toolbar`.
  - Formularios: `vm-form-field`, `vm-input`, `vm-select`, `vm-date`, `vm-switch` (todos ControlValueAccessor).
  - Carga masiva: `vm-file-upload`, `vm-import-result`.
  - Indicadores y gráficos: `vm-status-badge`, `vm-stat-card`, `vm-chart`.
  - Estructura y feedback: `vm-empty-state`, `vm-modal-header`/`footer`, `vm-password-requirements`, `vm-loading-bar`, directiva `vmBusy`.
  - Servicios: `VmConfirmService`, `VmNotifyService`.
  - Validadores: username, password, identification, mobilePhone, minAge, notEqualTo, matchField.
- **Migración de lo existente:**
  - `abp-pagination-controls` → `vm-pagination`.
  - `abp-modal-header`/`footer` → `vm-modal-*`.
  - `password-requirements` → `vm-password-requirements`.
  - Las clases de `_forms.scss` → `design-system/_forms.scss`.
  - `user-validation.ts` → validadores.

**Higiene del front:**
- ESLint (`@angular-eslint` 18) en lugar de TSLint.
- `test:ci` con TestBed zoneless.
- Solo npm.
- Arreglar `.dockerignore`.

---

## 7. Fases, tareas y responsables

Siglas: TL = Tech Lead, AR = arquitecto, UX = ui-designer, BE = backend, DB = database, FE = frontend, QA, DO = devops, CR = code-reviewer, DW = docs-writer.

### Fase 0 — Fundaciones
| ID | Responsable | Tarea |
|---|---|---|
| F0‑01 | AR+TL | Reescribir CLAUDE.md a la realidad del proyecto |
| F0‑02 | DO → TL | `.gitignore`: sacar CLAUDE.md y agregar `.env`, `appsettings.Development.json`, logs |
| F0‑03 | TL | `.claude/agents` (9), `.claude/skills` (10, incluido `commits-git`), `.claude/settings.json` con hooks e `includeCoAuthoredBy: false`, esqueleto de `AI/` y sus scripts; guardar en memoria la preferencia "commits sin Co-Authored-By" |
| F0‑04 | AR | `docs/requisitos/{criterios-aceptacion, supuestos, trazabilidad}.md`, `docs/arquitectura/{modelo-dominio, arquitectura}.md`, ADR‑001..007, `docs/api/contrato-api.md` v0 |
| F0‑05 | DO | Secretos fuera de los appsettings, `.env.example`, override de `App:PassPhrase` |
| F0‑06 | BE | Quitar LangVersion; arreglar `CreateUser_Test`; tests de `UserValidationRules`; borrar los restos acordados |
| F0‑07 | FE | Interceptor único, guard, ruta update-password, ESLint, test:ci, borrar protractor y archivos IIS, npm |
| F0‑08 | DB | Seed `administrador01` con contraseña desde `App__AdminPassword` y complejidad de contraseña de ABP alineada *(agregada al ejecutar: la limpieza acordada lo pedía y los seeds son del DBA)* |

**Gate G0.**

### Fase 1 — Infraestructura transversal (en paralelo)
| ID | Responsable | Tarea |
|---|---|---|
| F1‑01 | BE | Serilog + correlation id |
| F1‑02 | BE | Interceptor de auditoría create/update/delete + logs de login |
| F1‑03 | BE | JWE + `UserSession` + Logout + bearer en Swagger |
| F1‑04 | DB | Cifrado de campos + migración + re‑cifrado |
| F1‑05 | DB | Ejecutor de SP + `StoredProcedureCreator` + README de SP |
| F1‑06 | BE | `IBusinessClock`, `/health`, SMTP por configuración, CORS por env |
| F1‑07 | DO | Dockerfiles + `docker-compose.yml` en la raíz + `frontend/nginx.conf` |
| F1‑08 | FE | Base del design system + interceptores + `LoadingService` |
| F1‑09 | UX | Diseños de todas las pantallas en el canvas + handoffs; tu aprobación antes de la Fase 4 |

**F1‑07 en detalle:**
- **Servicios:** postgres:16 con healthcheck → migrator (`service_completed_successfully`) → api con healthcheck → web (nginx) → mailpit.
- **Configuración:** TZ America/Guayaquil y volumen para los logs.
- **nginx:** hace proxy de `/api`, `/AbpUserConfiguration`, `/signalr` (websocket), `/swagger` y `/health` hacia la api, sirviendo el front en el mismo origen.

**Gate G1.**

### Fase 2 — Dominio, migraciones, semillas
| ID | Responsable | Tarea |
|---|---|---|
| F2‑01 | BE | Entidades, VO, `User` extendido, roles estáticos, árbol **completo** de permisos + matriz, claves de localización |
| F2‑02 | BE | Managers (sección 2) + tests de dominio por regla |
| F2‑03 | DB | `Configurations/{Modulo}/*Configuration.cs`, índices parciales y únicos, checks, `xmin`, migración `Gym_Domain` |
| F2‑04 | DB | Semillas (catálogos, matriz de permisos, admin, menú, demo, lockout) |
| F2‑05 | DB | SQL 01–07 + implementaciones `Sql*` de los puertos + fakes |
| F2‑06 | QA | Proyecto `test/StarterKit.Project.IntegrationTests` (Testcontainers) |

F2‑02 y F2‑03 van en paralelo. F2‑06 prueba: 50 turnos concurrentes únicos, reinicio diario, exclusividad de `DeskSession`, menú por rol y máximo 2 asesores.

**Gate G2:** contrato API v1.

### Fase 3 — AppServices
| ID | Responsable | Tarea |
|---|---|---|
| F3‑01 | BE | Base compartida (`CatalogAppServiceBase`, inputs) |
| F3‑02 | BE | Security (va primero) |
| F3‑03 | BE | Attention |
| F3‑04 | BE | Members |
| F3‑05 | BE | Memberships |
| F3‑06 | BE | Dashboard |
| F3‑07 | QA | Tests de AppServices y de permisos por rol |
| F3‑08 | FE (dueño de proxies) | NSwag + `service-proxy.module.ts` por módulo |
| F3‑09 | QA | Postman v1 + newman |

F3‑02 a F3‑06 corren en worktrees paralelos.

**Gate G3.**

### Fase 4 — Pantallas (hasta 3 FE en paralelo, cada una con su diseño aprobado)
| ID | Pantalla |
|---|---|
| F4‑01 | Shell: menú desde la BD, guards, logout por API, badge de sesión de punto |
| F4‑02 | Account (login, forgot, reset) |
| F4‑03 | Bienvenida |
| F4‑04 | Usuarios |
| F4‑05 | Puntos + asignación de asesores |
| F4‑06 | Turnos |
| F4‑07 | Atención al socio |
| F4‑08 | Socios |
| F4‑09 | Planes y catálogos |

**Gate G4:** recorridos de QA por rol, fidelidad al diseño (UX) y aprobación del reviewer.

### Fase 5 — Carga masiva y dashboard
| ID | Responsable | Tarea |
|---|---|---|
| F5‑01 | BE | Import con MiniExcel + controller + plantillas |
| F5‑02 | FE | Modales de importación (usuarios y socios) |
| F5‑03 | DB | Ajuste de los SP del dashboard + índices |
| F5‑04 | FE | Pantalla del dashboard |
| F5‑05 | QA | Tests de importación + `postman/samples/*.xlsx|csv` con filas buenas y malas |

**Gate G5.**

### Fase 6 — Entrega
| ID | Responsable | Tarea |
|---|---|---|
| F6‑01 | DO | `scripts/smoke.ps1` y `smoke.sh`: compose up → esperar `/health` → newman |
| F6‑02 | QA | Postman final (`postman/GimnasioAtencion.postman_collection.json`, entornos local y docker) + `docs/qa/reporte-final.md` |
| F6‑03 | DW | README raíz, `backend/README.md`, `frontend/README.md`, README de SP, `AI/README.md` |
| F6‑04 | TL | Sincronizar `AI/` |
| F6‑05 | CR | Revisión completa + `/security-review` |
| F6‑06 | QA | Aceptación sobre un clon limpio, fila por fila de la matriz |
| F6‑07 | TL | Commit y push final con tu aprobación |

La colección Postman de F6‑02 tiene una carpeta por cada una de las 16 tablas, más login y alta/aprobación de usuarios. El README raíz incluye credenciales demo por rol y explica que `backend/` = Backend y `frontend/` = Frontend.

---

## 8. Matriz de trazabilidad (resumen; QA mantiene la completa en `docs/requisitos/trazabilidad.md`)

**Reglas de negocio:**
- Máximo 2 asesores por punto: F2‑02, F3‑03, F4‑05.
- Nunca dos usuarios a la vez en un punto: índice parcial + F2‑06.
- 4 roles: F2‑01, F2‑04.
- Búsqueda de socio por identificación: F3‑04.
- 5 procesos de atención: F3‑05, F4‑07.
- Socio registrado una sola vez: índice único + test.
- Datos de plan y beneficios: F3‑05, F4‑09.

**Backend:**
- Admin crea usuarios / Supervisor crea con aprobación: F3‑02, F4‑03/04.
- Reglas de usuario y contraseña, sin duplicados: F0‑06, F3‑02.
- Cifrado de datos sensibles: F1‑04 + ADR.
- Validaciones del socio: F2‑02 + validadores del front.
- Código de turno (7 caracteres, diario, por tipo): F2‑05 + F2‑06.
- Cambio de plan, cancelación y cambio de forma de pago con quién y cuándo: F3‑05.
- DDD: ADR‑001.
- Borrado lógico: FullAudited.
- Swagger: F1‑03.
- EF: transversal.
- JWT con claims cifrados: F1‑03.
- Al menos un SP: 7 funciones (F2‑05).

**Frontend:**
- Login con recuperación y validación previa: F3‑02, F4‑02.
- Bienvenida, turnos del día y pendientes de aprobación: F4‑03.
- Dashboard con indicadores y filtros de fecha: F5‑03/04.
- Usuarios del Admin con carga masiva: F4‑04, F5.
- Asignación de turnos del Supervisor: F4‑06.
- Atención del Asesor: F4‑07.
- Socios con estado y carga masiva: F4‑08, F5.
- Menú desde la BD por rol: F2‑04/05, F4‑01.
- Modular, rutas que llaman a módulos, protección de rutas: F4‑01.
- Interceptor: F1‑08.
- Mensajes y loading: F1‑08.
- Plantilla Metronic: transversal.

**Entrega:**
- Docker comunicado: F1‑07, F6‑01.
- Serilog CUD, errores, alertas y logins: F1‑01/02.
- Carpeta AI con skills y prompts: F0‑03, F6‑04.
- README por proyecto: F6‑03.
- Scripts de SP: `backend/db/StoreProcedure`.
- Postman CRUD por tabla + registro + login: F3‑09, F6‑02.
- Primer y último commit: TL, con tu aprobación.

---

## 9. Verificación

- **Backend:**
  - `dotnet build backend/StarterKit.Project.sln`.
  - `dotnet test` (unitarios + Testcontainers, que necesita Docker).
  - `cd backend/src/StarterKit.Project.Migrator && dotnet run` dos veces sin duplicar datos.
  - `psql \df fn_*` lista las funciones y `SELECT fn_ticket_next_code('INS', current_date)` devuelve `INS0001`.
- **Frontend:** `npm run lint`, `npm run test:ci`, `npm run build`.
- **Stack completo:**
  - `docker compose up -d` → `/health` 200 → login en http://localhost:4200 sin CORS.
  - El token es un JWE de 5 partes y no se puede leer en jwt.io.
  - Correo de recuperación visible en Mailpit (http://localhost:8025).
- **Logs:** `App_Data/Logs/app-*.log` con logins y errores; `audit-*.json` con create/update/delete sin datos sensibles.
- **BD:** el correo y la identificación aparecen como `enc:v1:…`; el password como hash.
- **API:** `npx newman run postman/GimnasioAtencion.postman_collection.json -e postman/docker.postman_environment.json` en verde, o el script `scripts/smoke.ps1`.
- **Recorridos por rol** (`administrador01`, `supervisor01`, `asesor0001`):
  - El menú es distinto para cada uno y una URL prohibida redirige.
  - Flujo completo: Supervisor emite turno → Asesor abre sesión de punto, toma el turno, inscribe, paga, cambia plan, cambia forma de pago y cancela.
  - Una 3ª asignación al punto y una 2ª sesión simultánea se rechazan.
  - Carga masiva con filas buenas y malas.
  - Dashboard con filtros de fecha.

## 10. Riesgos a vigilar

- **Correo cifrado:**
  - Solo permite búsqueda por igualdad, no por LIKE.
  - Hay que cubrir también `UserAccounts`, `UserLoginAttempts` y `AuditLogs`.
  - La clave debe ser la misma en Migrator y API, y perderla es perder los datos.
- **Zoneless:** los callbacks de ngx-bootstrap, sweetalert y apexcharts no refrescan la vista solos; usar signals o `markForCheck`.
- **Npgsql 8:** las funciones se llaman con `SELECT`, nunca con `CommandType.StoredProcedure`. Los scripts se despliegan con ADO crudo.
- **"Diario":** depende de `IBusinessClock` y de `TZ` en los contenedores.
- **JWE:** cuidar el tamaño de la cookie (claims mínimos) y el mapeo de claims de ABP (`MapInboundClaims=false`).
- **Merges en paralelo:** riesgo de conflictos en archivos críticos; se mitiga con dueño único y merges en serie.
- **NSwag:** requiere el API levantado.
- **Credenciales en el historial de git:** rotarlas; reescribir el historial solo con tu consentimiento.
