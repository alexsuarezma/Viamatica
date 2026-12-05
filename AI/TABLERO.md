# Tablero

Estados: `Pendiente` · `En curso` · `Revisión` · `Hecho` · `Bloqueado`.
Siglas: TL Tech Lead · AR solution-architect · UX ui-designer · BE backend-developer · DB database-engineer · FE frontend-developer · QA qa-engineer · DO devops-engineer · CR code-reviewer · DW docs-writer.

Plan completo: [PLAN-DESARROLLO.md](PLAN-DESARROLLO.md) · Flujo: [ORQUESTACION.md](ORQUESTACION.md)

## Fase 0 — Fundaciones

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F0-01 | AR+TL | Reescribir CLAUDE.md | Hecho | `CLAUDE.md` |
| F0-02 | TL | `.gitignore` (versionar CLAUDE.md, ignorar secretos/logs) | Hecho | `.gitignore` |
| F0-03 | TL | Agentes (9), skills (10), `.claude/settings.json` (hooks, sin coautoría), esqueleto `AI/` | Hecho | `.claude/`, `AI/` |
| F0-04 | AR | Requisitos REQ-xx, supuestos, trazabilidad, modelo de dominio, arquitectura, ADR-001..007, contrato API v0 | Hecho | |
| F0-05 | DO | Secretos fuera de appsettings, `.env.example`, `App:PassPhrase` por env | Hecho | Proyectos compilan; build de la sln bloqueado por IIS Express del usuario; tests sin regresiones; Web.Host arranca en Development; sin passphrase en Production falla con mensaje claro |
| F0-06 | BE | Quitar LangVersion, arreglar `CreateUser_Test`, tests `UserValidationRules`, borrar restos, desactivar auto-registro, quitar `EmailAddress.Contains` | Hecho | compilación por proyecto OK, dotnet test 46/0/1 (omitido: multi-tenant) |
| F0-07 | FE | Interceptor único, guard, ruta update-password, ESLint, `test:ci`, borrar protractor/IIS/yarn, quitar `/account/register` | Hecho | lint 0 errores (57 warnings), test:ci 4/4 zoneless, build OK |
| F0-08 | DB | Seed: `administrador01` con contraseña desde `App__AdminPassword` (reemplaza admin/123qwe) | Hecho | tests 47/0/1; Migrator ×2 OK; `administrador01` tenant 1 rol Admin; admin host desactivado; 5 settings de complejidad |
| G0 | TL | Gate: build/test/lint + CR + aprobación del usuario | Hecho | CR 2ª pasada APROBADO; dotnet test 55/0/0; lint 0 errores; build OK; test:ci 4/4 |
| F0-08b | DB | Correcciones G0: tests del seed (idempotencia, renombre, contraseña inválida, admin host), contraseña inyectada desde la config del proceso, SecurityStamp al renombrar, `CopyToPublishDirectory=Never` | Hecho | tests 55/0/0; publish sin appsettings.Development.json; TL: Web.Host arranca (swagger 200) y login administrador01 OK, admin/123qwe rechazado |

## Fase 1 — Transversales

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F1-01 | BE | Serilog + correlation id | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-02 | BE | Interceptor CUD + logs de login | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-03 | BE | JWE + `UserSession` + Logout + bearer en Swagger | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-04 | DB | Cifrado de campos + migración + re-cifrado | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-05 | DB | Ejecutor de SP + `StoredProcedureCreator` + README SP | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-06 | BE | `IBusinessClock`, `/health`, SMTP, CORS por env + `[DisableAuditing]` en DTOs sensibles | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-07 | DO | Dockerfiles + compose + nginx (exigir `DOTNET_ENVIRONMENT`/`ASPNETCORE_ENVIRONMENT` explícitos: el Migrator asume Development si faltan) | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-08 | FE | Base design system + interceptores + `LoadingService` | Hecho | integrada en `developer` (merge `1d21c6f`) |
| F1-09 | UX | Diseños de todas las pantallas + handoffs (aprobación del usuario) | Hecho | integrada en `developer` (merge `1d21c6f`) |
| G1 | TL | Gate | Hecho | aprobado por el usuario; merge `1d21c6f` en `developer` |

## Fase 2 — Dominio, migraciones, semillas

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F2-01 | TL (rol BE) | Entidades, VO, User extendido, roles, permisos + matriz, localización | Hecho | rama `feat/F2-dominio` (sin commit); build sin warnings nuevos; dotnet test 245/245; revisión única CAMBIOS REQUERIDOS → corregidos (permisos por método en `UserAppService`, `IsActive` fuera del mapeo, turno sin atenciones cargadas, clave CA5, asignación atómica en `Member`/`Plan`, `TicketCode.Parse`, test de matriz completa); CA3 ajustado |
| F2-02 | BE | Managers + tests de dominio (incluye: impedir borrar/desactivar/quitar rol Admin al último administrador activo — ABP sólo protegía al usuario `admin`). De F2-01: `EnrollAsync`/`ChangePlanAsync` llaman antes a `Membership.Expire(today)` sobre la vigente vencida (si no, choca con el único parcial → 500); el login exige `StatusId == ACT`; de F2-03: al borrar raíces (`FrontDesk`, `Plan`, `Ticket`) cargar antes los hijos (la cascada sólo marca los rastreados); los chequeos de duplicados de usuario (nombre, correo, identificación) con `SoftDelete` desactivado, si no el único sin filtro da 500 | Hecho | `8defaeb`; 10 managers + login exige ACT + `Clock.Provider = Utc` (S-03); tests por regla; revisión CAMBIOS REQUERIDOS → corregidos (hora UTC, admin inicial no se renombra, dejar de ser asesor libera el punto, demo no repone borrados, `xmin` en reactivación, tests faltantes); 311/311 |
| F2-03 | DB | Configuraciones EF + migración `Gym_Domain`. De F2-01: hijos (`UserDesk`, `Benefit`, `Attention`, `MembershipPaymentMethodChange`) por backing field (`_userDesks`…) con FK **requerida** y cascada (quitar de la colección = borrado lógico de ABP); `EmergencyContact` (record) con `ComplexProperty`/`OwnsOne` + converter de `MobilePhone`; `Identification`/`MobilePhone` con `ValueConverter` (Member.Identification compuesto con cifrado); `User.StatusId` default `'ACT'` + FK; `User.Identification` nullable (o rellenar `administrador01`) + `IsEncrypted()` + migrador de cifrado; `TicketSequence` PK compuesta; reiniciar secuencias tras sembrar Id fijos (`AttentionStatuses`, `PaymentMethods`); único parcial `Attentions(AdvisorUserId) WHERE StatusId = 2` | Hecho | migración `20261204212052_Gym_Domain` (19 tablas, únicos parciales, checks, `xmin`, FK `Users.StatusId` con siembra mínima de `UserStatuses` y backfill INA); respaldo `pg_dump` previo; Migrator ×2 idempotente; Down/Up OK; sin cambios de modelo pendientes; smoke API (health, login JWE, User/UserSession GetAll); dotnet test 249/249; revisión APROBADO — corregido I1 (teléfonos y contacto de emergencia fuera de `audit-*.json`) |
| F2-04 | DB | Seeds (catálogos, matriz, menú, demo, lockout). De F2-01: `RolePermissionSyncBuilder` concede y **revoca** según `RolePermissionMatrix` (hoy el grant-all da al Admin Tickets/Members) y borra los grants huérfanos `Pages.Users`, `Pages.Users.Activation`, `Pages.Roles`; claves `Menu.*` ya están en ambos XML; de F2-03: sembrar `AttentionStatuses` 1–4 y `PaymentMethods` 1–5 con Id explícito y luego `setval` de la secuencia (el índice `IX_Attentions_AdvisorUserId_InProgress` filtra `StatusId = 2`); el admin del host se desactiva con `ChangeStatus(INA)`, no con `IsActive = false` | Hecho | `e6cdaf6` (worktree, rol DB); Migrator ×2 y psql: matriz Admin 51 / Supervisor 14 / Asesor 20, 0 huérfanos, RoleMenus 16/6/4, lockout 5/900, secuencias ajustadas; compose con `App__SeedDemoData`/`App__DemoUserPassword` |
| F2-05 | DB | SQL 01–07 + `Sql*` + fakes | Hecho | `7a0deb0` (worktree, rol DB); funciones probadas con psql en transacciones con ROLLBACK; puertos `IMenuQueries`, `IWelcomeQueries`, `IDashboardQueries`, `IDeskSessionMaintenance` + fakes en `ProjectTestModule` |
| F2-06 | QA | IntegrationTests (Testcontainers) | Hecho | `aebe81f`; `StarterKit.Project.IntegrationTests` sobre postgres:16-alpine: 9/9 (turnos concurrentes, reinicio diario, agotado, sesión de punto exclusiva, xmin, una vigente por socio, cifrado en reposo, menú por rol, cierre de abandonadas en UTC) |
| G2 | TL | Gate + contrato API v1 | Hecho | aprobado por el usuario: errores de negocio → 400, `DateOnly` como `yyyy-MM-dd`, sin SignalR en v1; contrato v1; merge en `developer` |

## Fase 3 — AppServices

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F3-01 | BE | `CatalogAppServiceBase` + inputs comunes | Hecho | `CatalogAppServiceBase` + DTOs comunes (`GetCatalogInput`, `DateRangeInput`…) + 5 catálogos; filtro propio: reglas de negocio → HTTP 400 |
| F3-02 | BE | Security (incluye mover reglas y mensajes en inglés sin `L()` de `UserAppService` a `UserAdministrationManager`). **Bloquea G3:** hoy el Supervisor con `Users.Create` puede crear usuarios ACT con cualquier rol por el `CreateAsync` de la plantilla (falta PEN + `RoleNotAssignable`); `ChangePassword` debe quedar para cualquier autenticado (el atributo de clase lo impide al Asesor) | Hecho | `UserAdministration`, `Menu`, `Welcome`, `Account` (reset 30 min, revoca sesiones); `UserAppService` de la plantilla restringido al Admin (cierra el hueco del Supervisor); roles estáticos no se renombran |
| F3-03 | BE | Attention. De F2: worker periódico que llama `IDeskSessionMaintenance` y registra en el log los cierres (el `UPDATE` de 07 no pasa por el interceptor); traducir a error de negocio la carrera del único parcial en `DeskSessionManager.OpenAsync` y el `AbpDbConcurrencyException` de reactivaciones simultáneas (hoy 500) | Hecho | `FrontDesk`, `DeskAssignment`, `DeskSession`, `Ticket`, `Attention`; logout cierra la sesión de punto; worker de 5 min; carreras de apertura/reactivación → 400 |
| F3-04 | BE | Members | Hecho | `Member` (filtro por identificación cifrada por igualdad, historial) |
| F3-05 | BE | Memberships | Hecho | `Plan` (beneficios sincronizados por la raíz), `Benefit`, `Membership` (Enroll atómico socio+membresía+pago), `Payment` |
| F3-06 | BE | Dashboard. De F2-05: `byAttentionType` por punto (no lo cubre 05); 03 y 06 fijan `America/Guayaquil` en el SQL (si cambia `App:BusinessTimeZone`, pasarla como parámetro) | Hecho | `Dashboard` (usuarios, puntos con `byAttentionType`, personal); swagger expone `DateOnly` como `yyyy-MM-dd` |
| F3-07 | QA | Tests AppServices + permisos por rol | Hecho | mínimo (decisión del usuario): permisos por rol y alta PEN del Supervisor; 315/315 |
| F3-08 | FE | NSwag + `service-proxy.module.ts` | Hecho | NSwag regenerado (26 proxies, `DateOnly` → `string`), registrados en `service-proxy.module.ts`; `tsc` del front OK |
| F3-09 | QA | Postman v1 + newman | Hecho | `postman/` generada por `build-collection.mjs` (14 carpetas, autocontenida, contraseñas sólo por entorno); newman local 76/76 requests, 84/84 aserciones |
| G3 | TL | Gate | Hecho | aprobado por el usuario; merge en `developer` |

## Fase 4 — Pantallas

| ID | Resp. | Pantalla | Estado | Evidencia |
|---|---|---|---|---|
| F4-01 | FE | Shell (menú BD, guards, logout API, badge sesión de punto) | Hecho | `530f105`: menú desde la BD con estados, `permissionGuard`, logout por API, `vm-desk-session-badge`, rutas por módulo; bienvenida reemplaza a home |
| F4-02 | FE | Account (login, forgot, reset) | Hecho | olvidé/restablecer contraseña (ejecutor A, worktree) |
| F4-03 | FE | Bienvenida | Hecho | bienvenida por rol (ejecutor A) |
| F4-04 | FE | Usuarios | Hecho | usuarios con filtros, alta/edición/consulta, aprobar/rechazar, estado y desbloqueo; módulo viejo `app/users` retirado (ejecutor B) |
| F4-05 | FE | Puntos + asignación de asesores | Hecho | puntos y tablero de asignación, DS `vm-desk-card` (ejecutor B) |
| F4-06 | FE | Turnos | Hecho | emisión y tablero del día con refresco 15 s (ejecutor C) |
| F4-07 | FE | Atención al socio | Hecho | atención con stepper, sesión de punto y heartbeat 60 s, procesos INS/PAG/CPL/CFP/CAN (ejecutor C) |
| F4-08 | FE | Socios | Hecho | socios con historial; formulario reutilizado en atención (ejecutor C) |
| F4-09 | FE | Planes y catálogos | Hecho | planes con beneficios y pantalla genérica de 5 catálogos, DS `vm-catalog-page`/`vm-catalog-edit-modal` (ejecutor A) |
| G4 | TL | Gate (QA por rol + fidelidad UX + CR) | Hecho | aprobado por el usuario (probó en el navegador); merge en `developer`; pendientes de pulido anotados en la bitácora |

## Fase 5 — Carga masiva y dashboard

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F5-01 | BE | Import MiniExcel + controller + plantillas | Hecho | `ImportController` (POST usuarios/socios, plantillas xlsx/csv), servicios con UoW por fila, MiniExcel 1.47.1 (Apache-2.0), correo de restablecimiento por job en segundo plano; smoke real OK (ejecutor en worktree) |
| F5-02 | FE | Modales de importación | Hecho | modal reutilizable `@shared/import` con `vm-file-upload` y `vm-import-result` en Usuarios y Socios |
| F5-03 | DB | SP del dashboard + índices | Hecho | cubierto por F2-05 (funciones 04–06) y los índices de `Gym_Domain` (`Tickets(BusinessDate, DeskId)`, `Attentions(AdvisorUserId, StatusId)`); sin cambios |
| F5-04 | FE | Pantalla dashboard | Hecho | dashboard con `vm-chart` (ng-apexcharts 1.11.0 + apexcharts 3.54.1, MIT) en entrada propia para no inflar el chunk compartido (ejecutor en worktree) |
| F5-05 | QA | Tests de importación + muestras | Hecho | mínimo: 1 test por servicio de importación (317/317) y muestras en `postman/samples/` |
| G5 | TL | Gate | Hecho | aprobado por el usuario; merge en `developer` |

## Fase 6 — Entrega

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F6-01 | DO | Smoke scripts | Hecho | `6ff38bc`: `scripts/smoke.ps1`, `scripts/smoke.sh`, `scripts/run-postman.ps1`; `frontend/Dockerfile` sin workaround (`npm ci`) |
| F6-02 | QA | Postman final + reporte final | Hecho | `b8def9f`: colección generada por `postman/build-collection.mjs` (CRUD por tabla + importación), newman 131 requests / 141 aserciones / 0 fallos; `docs/qa/reporte-final.md` |
| F6-03 | DW | READMEs | Hecho | `9e9d876`: `README.md`, `backend/README.md`, `frontend/README.md`, tabla de `vm-*` en el skill `design-system` |
| F6-04 | TL | Sincronizar `AI/` | Hecho | `sync-ai-folder.mjs` (agents, skills, settings, índice de prompts); `AI/README.md`; prompts de kiro-cli en `AI/prompts/usuario/` |
| F6-05 | CR | Revisión completa + `/security-review` | Hecho | revisión CAMBIOS REQUERIDOS → corregidos en `5eba177` (filtro de auditoría, log de nginx, revocación de sesiones, CRUD de plantilla oculto, límite de descompresión, anulación de pagos, correo de reset asíncrono, `ExpiredMembershipWorker`, NSwag); 317/317 y newman OK; hallazgos bajos en el reporte de QA §5 |
| F6-06 | QA | Aceptación en clon limpio | Hecho | `1b83065`: clon limpio + Docker: 5 imágenes, migrator 0, API healthy, smoke 6/6, newman 0 fallos, logs sin datos sensibles (reporte de QA §6) |
| F6-07 | TL | Commit/push final (con aprobación) | Pendiente | |

## Bitácora

- 2026-12-04 — Plan aprobado. F0-01, F0-02, F0-03 completados por el TL. Los agentes del equipo se lanzan como `general-purpose` cargando `.claude/agents/{rol}.md` hasta reiniciar la sesión (Claude Code registra los tipos de agente al iniciar).
- 2026-12-04 — F0-05 (DO) PARTIAL: secretos movidos a `appsettings.Development.json` (ignorado) + `.env.example` + `PassPhraseConfigurer`. Riesgo: rotar credenciales y passphrase expuestos en `0af74fa`. Lanzado F0-06 (BE).
- 2026-12-04 — Los tipos de agente de `.claude/agents` ya están registrados en la sesión; desde aquí se lanzan con su `subagent_type` propio.
- 2026-12-04 — F0-07 (FE) DONE: interceptor único, guard → `/app/home`, update-password con su módulo lazy, sin registro, ESLint, test:ci zoneless, limpieza IIS/protractor/yarn. Pendiente para F1-08: `ServiceProxyModule` se reinstancia en módulos lazy; `.npmrc legacy-peer-deps` por `abp-ng2-module@10`.
- 2026-12-04 — F0-06 (BE) DONE: LangVersion fuera, restos borrados, `Register` eliminado (NSwag se regenera en F3-08), filtro sin `EmailAddress.Contains`, bug de `LocalizationSourceName` en `UserAppService` corregido, tests 46/0/1. Lanzado F0-08 (DB).
- 2026-12-04 — F0-08 (DB) DONE. TL: Migrator copia `appsettings.*.json` a la salida (corre sin variables de entorno en Development, verificado) y documentado `App__AdminPassword` en `docs/operacion/configuracion.md`.
- 2026-12-04 — G0: code-reviewer CAMBIOS REQUERIDOS. TL corrigió: (1) `SecurityKey` placeholder → vacío (la API no arranca sin clave), (2) registro de prompts sin notificaciones de subagentes + `redact()` ampliado (JSON y hex), (3) `backend/.dockerignore` excluye `appsettings.Development.json`/`.env`; menores: `frontend/Properties` borrado, `prefer-standalone` en warn, `.npmrc` documentado, coma final en appsettings, `ui-designer` con herramientas acotadas, F0-08 agregado al plan. Pendiente usuario: rotar credenciales y passphrase del commit `0af74fa` y también los valores locales de `appsettings.Development.json`.
- 2026-12-04 — F0-04 (AR) se cortó por límite de uso tras escribir requisitos, supuestos, trazabilidad y modelo de dominio; reanudado para arquitectura, ADRs y contrato API.
- 2026-12-04 — F0-04 (AR) DONE: 89 REQ, 56 supuestos, 7 ADR, contrato API v0. Usuario resolvió P-01, P-02, P-04, P-06, P-07 (ver `docs/requisitos/supuestos.md`). CR 2ª pasada: APROBADO.
- 2026-12-04 — G0 aprobado por el usuario: commit `c032033` en `feat/F0-fundaciones`, merge `b3e0286` en `developer` (sin push). Inicia Fase 1 en worktrees paralelos: BE-A (F1-01+F1-02), BE-B (F1-03), DB (F1-04+F1-05), DO (F1-07), FE (F1-08), UX (F1-09). F1-06 después de integrar BE-A (mismo Startup).
- 2026-12-04 — F1-01/02 (BE): CR CAMBIOS REQUERIDOS (auditoría antes del commit de la UoW; `Setting.Value` sensible) → en corrección. F1-03 (BE) DONE → en revisión; requiere migración `UserSessions` (DB, tras integrar F1-04). F1-04/05 (DB) DONE → en revisión; la BD local quedó cifrada con la clave del worktree del DBA (el TL la copiará a la config local al integrar). Pendiente BE: `[DisableAuditing]` en `AuthenticateModel.UserNameOrEmailAddress`, `UserDto/CreateUserDto.EmailAddress` (se suma a F1-06).
- 2026-12-04 — F1-08 (FE) DONE → en revisión. Claves faltantes para F1-06: NoRecordsFound, ErrorLoadingData, Retry, Pagination, Previous, Next, Confirm, AccessDeniedMessage, InvalidIdentification, InvalidMobilePhone, MinAgeRequired ({0}=años), ValuesMustBeDifferent.
- 2026-12-04 — F1-03: CR CAMBIOS REQUERIDOS (JWS plano aceptado; invalidación de caché antes de persistir + caché deslizante; DbSet sin migración; regla CannotRevokeOwnSession en el AppService) → en corrección. Integrar sólo junto con la migración `UserSessions` del DBA. Pendientes: contrato §3.5 a `Guid` y ADR-003 `Jti/LoginTime` (AR); Logout cierra DeskSession (F3-03); RevokeAllAsync al cambiar estado/eliminar/restablecer contraseña (F3-02).
- 2026-12-04 — F1-04/05 (DB): CR CAMBIOS REQUERIDOS (Encrypt acepta entradas con prefijo → filas ilegibles/DoS del seed; Decrypt sin autenticación y migrador sin verificar clave; faltan `[DisableAuditing]` incl. contraseñas en ChangePassword/ResetPassword; falta test de login por correo) → en corrección (se le autorizó tocar esos DTOs). F1-07 (DO) DONE → en revisión. Pendientes F1-07: `/health` (F1-06) para quitar `API_HEALTH_PATH`; regenerar `package-lock.json` con binarios linux (FE); `UseForwardedHeaders` (va en corrección de F1-01).
- 2026-12-04 — F1-08 (FE): CR CAMBIOS REQUERIDOS (12 claves de localización faltantes → las agrega el FE en ambos XML por excepción; 401 doble con AbpHttpInterceptor y returnUrl sin usar) → en corrección; también regenera package-lock con binarios linux para Docker.
- 2026-12-04 — F1-07 (DO): CR CAMBIOS REQUERIDOS (ASPNETCORE_FORWARDEDHEADERS_ENABLED en api; cabeceras de seguridad en nginx) → en corrección. Integrar junto con F1-06 (/health). Sesión pausada por límite de uso: ningún worktree de F1 está integrado aún.
- 2026-12-04 — F1-09 (UX) DONE: 13 diseños **aprobados por el usuario**; UserForm alineado (un rol + identificación), `vm-catalog-page` al DS, Welcome reemplaza Backoffice.
- 2026-12-04 — F1-01/02 APROBADA (2.ª revisión) e **integrada** en `feat/F1-transversales` (commit 73591fc, merge bad4097; build OK, 69/69). Integración por rama de fase local aprobada por el usuario; `developer` se toca en G1.
- 2026-12-04 — **Modo ahorro** (pedido del usuario: gastar la mitad): máx. 2 ejecutores en paralelo, todo en Sonnet salvo TL y revisión de seguridad final, una revisión por tarea, QA en el gate. Se canceló la 2.ª revisión de F1-07 (la verifica el TL). Ver skill `equipo-agentes` § Modo ahorro.
- 2026-12-04 — Integradas en `feat/F1-transversales`: F1-04/05 (verificado por TL: testigo de clave, prefijo falso cifrado, 84/84) y F1-03 (CR 2.ª revisión APROBADO); build OK y 126/126 tras los merges. F1-07 verificado por TL e integrado: se reemplazó `ASPNETCORE_FORWARDEDHEADERS_ENABLED` por `App__ForwardedHeaders__KnownNetworks` con subred fija de compose (evita doble procesamiento de X-Forwarded-*). En curso: F1-06 (BE, incluye pendientes menores de las revisiones) y F1-08 (FE). Pendiente: migración `UserSessions` (DB) — sin ella el login falla en PostgreSQL.
- 2026-12-04 — F1-08 (FE) verificado por TL e integrado. F1-06 (BE) integrado (verificado por TL: /health 200, CORS, 139/139). El merge de F1-06 dejó marcas de conflicto en los XML de localización; corregido en el commit siguiente. Sólo falta F1-03b (migración UserSessions, DB) para el gate G1.
- 2026-12-04 — F1-03b (DB) integrada. Smoke del API integrado por TL: /health 200; login administrador01 200 con JWE de 5 partes; UserSession/GetAll 200 con X-Correlation-Id; Logout 200 y el mismo token 401; JWS falso 401; audit-*.json sin correos/enc:v1/hashes; login en log Security. Claves nuevas copiadas a los appsettings.Development.json locales (ignorados). Build OK, 139/139. **G1: esperando aprobación del usuario.**
- 2026-12-04 — **Sesión en kiro-cli** (Claude Opus 5.5). El usuario pide **equipo reducido**: el TL implementa directamente con el rol que toca (BE, DB…) siguiendo sus skills, y se lanza un solo subagente revisor por tarea; QA en el gate. Rama de fase `feat/F2-dominio` desde `developer`. El handoff y el steering de `.kiro/` quedan sin commitear (decisión del usuario).
- 2026-12-04 — F2-01 (TL con rol BE) DONE: catálogos con `CatalogEntity` (S-50), VO `Identification`/`MobilePhone`/`EmergencyContact`/`TicketCode` como `sealed record` con regex ASCII, `User` extendido (estado, aprobación, reset 30 min; `IsActive` derivado), roles estáticos Admin/Supervisor/Asesor, agregados `FrontDesk`, `DeskSession`, `Ticket`→`Attention`, `Member`, `Plan`→`Benefit`, `Membership`→historial, `Payment`, `Menu`/`RoleMenu`, puerto `ITicketCodeGenerator`; `BusinessRuleException` (clave + mensaje localizado); árbol completo `Pages.*` + `RolePermissionMatrix`; claves en ambos XML (permisos, errores, `Menu.*`). Retirados `Pages.Users`, `Pages.Users.Activation`, `Pages.Roles` (también en 3 literales del front). Revisión: CAMBIOS REQUERIDOS → corregidos por el TL; build OK, 245/245. Pendientes repartidos en F2-02, F2-03, F2-04 y F3-02 (ver sus filas). Hasta F2-03 la rama no corre contra PostgreSQL (columnas nuevas de `Users` sin migración). Front sin `npm run build` (falta `npm ci`).
- 2026-12-04 — F2-01 commiteada (`ca8f4da`, con aprobación del usuario). F2-03 (TL con rol DB) DONE: configuraciones por recurso en `Configurations/{Security,Attention,Members,Memberships}`, `DomainValueConverters` (VO y VO+cifrado), DbSets, cifrado de `User.Identification` y `Member.Identification/Email` (+ migrador de cifrado), `EmergencyContact` como `OwnsOne` (`ComplexProperty` no funciona en EF 8 InMemory). `dotnet-ef` 8.0.8 instalado en `E:\tools\ef` (el global es 6.0.8). Revisión APROBADO; I1 corregido (reglas de datos sensibles: `Phone`, `EmergencyContact` y owned types). Pendiente del arquitecto: alinear `modelo-dominio.md` §3.2 (1100, no 512) y §5/§11 (únicos de `Users` por `(TenantId, X)`).
- 2026-12-04 — F2 completa en `feat/F2-dominio`: F2-05 y F2-04 los hizo un subagente con rol DB, cada uno en su worktree (las llamadas a subagentes bloquean al TL, así que no hubo paralelismo real con F2-02); F2-02 y F2-06 los hizo el TL. Una revisión conjunta de F2-02/04/05 encontró que `Clock.Now` era hora local (faltaba `Clock.Provider = Utc`, S-03): corregido y cubierto por un test de integración. Documentación alineada (pendientes del arquitecto). Herramienta: `dotnet-ef` 8.0.8 en `E:\tools\ef`. **G2: esperando decisiones del contrato v1 y aprobación del usuario.**
- 2026-12-04 — **G2 aprobado.** El usuario pide **pruebas mínimas**: sólo los tests necesarios dentro de cada tarea (reglas nuevas que no cubra el dominio), sin pruebas de integración ni revisiones extensas por tarea; la verificación completa o de integración se hace al cerrar la fase **sólo si el usuario lo indica**. Inicia F3.
- 2026-12-04 — F3 completa en `feat/F3-appservices` con pruebas mínimas (pedido del usuario). Smoke real del API y newman 76/76. Se cortó la luz a mitad de F3-08; no se perdió trabajo. `newman` 6 instalado en `E:\tools\newman`. **G3: esperando aprobación del usuario.**
- 2026-12-04 — F4 en `feat/F4-pantallas`: el TL hizo el shell (F4-01) y lanzó **3 ejecutores frontend en paralelo** (llamadas simultáneas, cada uno en su worktree): A account/bienvenida/planes/catálogos, B usuarios/puntos/asignación, C turnos/atención/socios. Integración con conflictos sólo en `index.ts` del DS y `attention.routes.ts`; XML sin claves duplicadas (647 en cada uno). Pendientes para el pulido de G4: el API no trae fin de bloqueo (`UserListDto`), nombres de asesores y quién ocupa el punto (`FrontDeskDto`, `DeskOccupied`), ni si un punto tiene asesores en `FrontDesk.GetLookup`; los errores de negocio se ven dos veces (diálogo de ABP + alerta en línea); faltan pantallas de Menús y Sesiones de usuario (están en el menú del Admin pero no tienen handoff); documentar los `vm-*` nuevos en el skill `design-system`.
- 2026-12-04 — F5 en `feat/F5-importacion-dashboard` con 2 ejecutores en paralelo (carga masiva completa y dashboard). Datos de prueba que dejó la importación en la BD local: usuarios `asesor.import01/02/04/11/12`, `superv.import03`, `asesor.lopez01`, `asesor.smoke13` y socios `0960000001`–`0960000004`; 7 jobs de correo reintentando (sin SMTP local). Pendientes: specs y documentación de los `vm-*` nuevos, requests de importación en Postman (F6-02), KPI "Bloqueados" suma BLO + bloqueo temporal (puede contar dos veces). Lección: borrar el enlace de `node_modules` antes de `git worktree remove` (lo sigue y borra dependencias).
- 2026-12-05 — F6 en `feat/F6-entrega` (el usuario pidió **no hacer push**): Postman completo, smoke y aceptación en clon limpio con Docker (ejecutor DevOps en paralelo), READMEs (ejecutor docs) y revisión de seguridad final, cuyas correcciones aplicó el TL. Pendientes que quedan fuera de la entrega: pantallas de Menús y Sesiones de usuario, datos faltantes en algunos DTO, errores de negocio mostrados dos veces, KPI "Bloqueados", specs de los `vm-*` nuevos y los hallazgos bajos de seguridad (ver `docs/qa/reporte-final.md` §4 y §5). F6-07 (push) queda a decisión del usuario. **G6: esperando aprobación del usuario.**
