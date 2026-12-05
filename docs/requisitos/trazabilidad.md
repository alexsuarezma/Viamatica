# Matriz de trazabilidad REQ → tareas → verificación

> Versión 1.0 — F0-04 (solution-architect) · 2026-12-04. La mantiene el **qa-engineer** a partir de F2: completa la columna *Evidencia* y cambia *Estado* en cada gate.
> Requisitos: [`criterios-aceptacion.md`](criterios-aceptacion.md) · Tareas: [`AI/TABLERO.md`](../../AI/TABLERO.md) · Supuestos: [`supuestos.md`](supuestos.md).

## Leyenda de verificación

| Código | Tipo | Dónde |
|---|---|---|
| **UT** | Prueba unitaria xUnit (InMemory, puertos SQL con fakes) | `backend/test/StarterKit.Project.Tests/App/{Modulo}/…` |
| **IT** | Prueba de integración con Testcontainers (PostgreSQL 16 real) | `backend/test/StarterKit.Project.IntegrationTests/…` |
| **FE** | Prueba unitaria Angular (`npm run test:ci`, TestBed zoneless) | `frontend/src/**/*.spec.ts` |
| **PM** | Postman + newman; el número es la carpeta de la colección (skill `qa-postman`) | `postman/GimnasioAtencion.postman_collection.json` |
| **RM** | Recorrido manual por rol (cierre de F4 y F6) | `docs/qa/fase-N.md`, `docs/qa/reporte-final.md` |
| **INS** | Inspección de código, artefacto o BD (code-reviewer / QA) | — |

**Carpetas Postman.**

| N.º | Carpeta | N.º | Carpeta |
|---|---|---|---|
| 00 | Auth | 10 | attention |
| 01 | Registro y aprobación de usuarios | 11 | member |
| 02 | rol | 12 | payment |
| 03 | user | 13 | membershipstatus |
| 04 | userstatus | 14 | methodpayment |
| 05 | frontdesk | 15 | membership |
| 06 | userdesk | 16 | plan |
| 07 | ticket | 17 | benefit |
| 08 | attentiontype | 18 | Flujo completo de atención |
| 09 | attentionstatus | 19 | Negativos |

Se agregan además 20 (Bienvenida, menú y dashboard) y 21 (Importación).

**Estado.** `Pendiente` → `En curso` → `Verificado` (con evidencia) / `Falla`.

---

## R — Reglas de negocio y esquema

| REQ | Título | Tareas | Verificación prevista | Estado | Evidencia |
|---|---|---|---|---|---|
| REQ-R01 | Esquema de datos de las 16 tablas | F0-04, F2-01, F2-03 | INS (`modelo-dominio.md` vs migración); IT (migración + seed dos veces sin duplicar) | Pendiente | |
| REQ-R02 | Tipos de usuario y roles | F0-08, F2-01, F2-04 | UT (seed de roles estáticos, un rol por usuario, `RoleNotAssignable`); PM 00 (login por rol), 02 | Pendiente | |
| REQ-R03 | Máx. 2 asesores por punto | F2-02, F2-03, F3-03, F4-05, F2-06 | UT `FrontDeskManager_Tests` (3.º asesor, ya asignado, reactivación); IT concurrencia `xmin`; PM 06, 19; RM Supervisor | Pendiente | |
| REQ-R04 | Uso exclusivo del punto | F2-02, F2-03, F2-06, F3-03, F4-01, F4-07 | UT `DeskSessionManager_Tests`; IT índice parcial con 2 aperturas simultáneas; PM 19 (2.ª sesión); RM Asesor ×2 | Pendiente | |
| REQ-R05 | Supervisor asigna asesores | F2-02, F3-03, F4-05 | UT `DeskAssignmentAppService_Tests` (por rol); PM 06; RM Supervisor | Pendiente | |
| REQ-R06 | Supervisor asigna turnos por punto | F2-02, F3-03, F4-06 | UT `TicketManager_Tests`, `TicketAppService_Tests`; PM 07, 18; RM Supervisor | Pendiente | |
| REQ-R07 | Asesor atiende turnos de su punto | F2-02, F3-03, F4-07 | UT `AttentionManager_Tests` (cola, otro punto, uno a la vez); PM 10, 18; RM Asesor | Pendiente | |
| REQ-R08 | Registrar socio y buscar por identificación | F3-04, F4-07, F4-08 | UT `MemberAppService_Tests.GetByIdentification`; IT búsqueda por igualdad sobre columna cifrada; PM 11; RM Asesor | Pendiente | |
| REQ-R09 | Catálogo de 5 procesos | F2-04, F3-01, F3-03, F4-07 | UT seed `AttentionTypes`, protección de sistema; PM 08, 18 | Pendiente | |
| REQ-R10 | Inscripción (socio + plan + forma de pago) | F2-02, F3-05, F4-07 | UT `MembershipManager_Tests.Enroll*` (atomicidad, vigente, plan inactivo); PM 15, 18; RM Asesor | Pendiente | |
| REQ-R11 | Registro de pagos | F2-02, F3-05, F4-07 | UT `PaymentAppService_Tests`; PM 12, 18 | Pendiente | |
| REQ-R12 | Socio único por identificación | F2-02, F2-03, F3-04, F2-06 | UT duplicado y restauración de eliminado; IT índice único sin filtro + concurrencia; PM 19 | Pendiente | |
| REQ-R13 | Datos del socio | F2-01, F3-04, F4-08 | UT validación de obligatorios y longitudes; PM 11; FE formulario | Pendiente | |
| REQ-R14 | Datos del plan | F2-01, F2-02, F3-05, F4-09 | UT `PlanAppService_Tests`; PM 16, 17; RM Admin | Pendiente | |

## B — Backend

| REQ | Título | Tareas | Verificación prevista | Estado | Evidencia |
|---|---|---|---|---|---|
| REQ-B01 | CRUD de usuarios por Admin | F2-02, F3-02, F3-07, F4-04 | UT `UserAdministrationAppService_Tests` (alta ACT, edición, borrado lógico, auto-modificación, último administrador activo S-56); PM 03; RM Admin | Pendiente | |
| REQ-B02 | Alta por Supervisor + aprobación | F2-02, F3-02, F3-07, F4-03, F4-04 | UT (PEN, aprobar, rechazar, no pendiente, autorización Supervisor, alcance "sólo los suyos"); PM 01; RM Supervisor → Admin | Pendiente | |
| REQ-B03 | Longitud del nombre de usuario | F0-06, F2-02, F3-02, F1-08 | UT `UserValidationRules_Tests` (9/10/24/25); FE `user-validation.spec.ts`; PM 19 | Pendiente | |
| REQ-B04 | Formato del nombre de usuario | F0-06, F2-02, F3-02, F1-08 | UT (dígito inicial, 1 dígito, `_ - espacio ñ`, válido); FE validador `username`; PM 19 | Pendiente | |
| REQ-B05 | Nombre de usuario no duplicado | F2-02, F3-02 | UT duplicado, mayúsculas/minúsculas, eliminado, correo/identificación; PM 19 | Pendiente | |
| REQ-B06 | Reglas de contraseña | F0-06, F3-02, F1-08, F4-02 | UT (casos válido + 7 inválidos); FE `vm-password-requirements` + validador; PM 19 | Pendiente | |
| REQ-B07 | Hash y cifrado de datos sensibles | F1-04, F1-02, F3-02 | IT (`enc:v1:` en BD, lectura en claro, login por correo, idempotencia del re-cifrado); INS logs y `AuditLogs` | Pendiente | |
| REQ-B08 | Estados del usuario y acceso | F1-03, F2-02, F3-02 | UT transiciones válidas/inválidas, login denegado no-ACT, revocación al inactivar; IT lockout 5/900 s; PM 03, 19 | Pendiente | |
| REQ-B09 | CRUD de socios | F2-02, F3-04, F4-08 | UT `MemberAppService_Tests` (CRUD, borrado con vigente, por rol, filtro); PM 11 | Pendiente | |
| REQ-B10 | Identificación del socio | F2-01, F2-02, F3-04, F1-08 | UT VO `Identification_Tests`; FE validador `identification`; PM 19 | Pendiente | |
| REQ-B11 | Edad mínima 16 | F2-01, F2-02, F1-06, F1-08 | UT `Member_Tests` con `FakeBusinessClock` (exacto 16, un día menos, edición); FE `minAge`; PM 19 | Pendiente | |
| REQ-B12 | Dirección 15–120 | F2-01, F2-03, F1-08 | UT (14/15/120/121 con `Trim`); IT check en BD | Pendiente | |
| REQ-B13 | Teléfonos `09` + 8 dígitos | F2-01, F1-08 | UT VO `MobilePhone_Tests`; FE validador `mobilePhone` | Pendiente | |
| REQ-B14 | Teléfono de emergencia ≠ teléfono | F2-01, F2-02, F1-08 | UT `Member_Tests.Emergency_phone_equal_is_rejected`; FE `notEqualTo` | Pendiente | |
| REQ-B15 | CRUD de turnos | F2-02, F3-03, F4-06 | UT `TicketAppService_Tests` (emitir, reasignar, anular, por rol); PM 07 | Pendiente | |
| REQ-B16 | Formato del código de turno | F2-01, F2-03, F2-05 | UT VO `TicketCode_Tests`; IT check de BD + tope 9999 (`TicketSequenceExhausted`) | Pendiente | |
| REQ-B17 | Secuencia diaria | F2-05, F2-06, F1-06 | IT 50 emisiones concurrentes → `INS0001…INS0050`; IT reinicio por `BusinessDate`; IT rollback no consume número; UT `BusinessDate` con reloj UTC/Guayaquil | Pendiente | |
| REQ-B18 | Prefijo por tipo de atención | F2-05, F3-03 | IT secuencia independiente por tipo; INS `SELECT fn_ticket_next_code('INS', current_date)` → `INS0001`; PM 07 | Pendiente | |
| REQ-B19 | CRUD de membresías | F2-02, F2-03, F3-05 | UT `MembershipAppService_Tests` (por rol); IT índice único parcial de vigentes; PM 15 | Pendiente | |
| REQ-B20 | Cambio de plan (REE + CPL, misma EndDate) | F2-02, F3-05, F4-07 | UT `MembershipManager_Tests.ChangePlan*` (ACT→REE, CPL→REE, mismo plan, inactivo, atomicidad); PM 15, 18 | Pendiente | |
| REQ-B21 | Cancelación (estado + EndDate) | F2-02, F3-05, F4-07 | UT `Cancel*` (EndDate = hoy, no vigente, reinscripción); PM 15, 18 | Pendiente | |
| REQ-B22 | Cambio de forma de pago con quién/cuándo | F2-02, F3-05, F4-07 | UT `ChangePaymentMethod*` (historial con usuario y hora, misma forma); PM 15, 18 | Pendiente | |
| REQ-B23 | CRUD de las demás tablas | F3-01, F3-02, F3-03, F3-05, F3-09, F6-02 | UT `CatalogAppServiceBase` + protección `IsSystem`; PM 02, 04, 05, 06, 08, 09, 10, 12, 13, 14, 16, 17 | Pendiente | |
| REQ-B24 | Recuperación de contraseña (API) | F1-06, F3-02, F4-02 | UT (respuesta neutra, código vencido/usado/incorrecto, revocación); RM con Mailpit; PM 00 | Pendiente | |
| REQ-B25 | Autenticación, sesiones y logout | F1-03, F3-02 | UT/IT `UserSession` (crear, logout, revocar, expirar → 401); PM 00 (logout → 401) | Pendiente | |
| REQ-B26 | Menú por rol desde la BD (API) | F2-04, F2-05, F3-02, F2-06 | IT `fn_menu_by_user` distinto por rol + ancestros; UT seed `MenuCreator` por rol; PM 20 | Pendiente | |
| REQ-B27 | Carga masiva (API) | F5-01, F5-05 | UT importación (buenas/malas, límites, extensión, duplicados en archivo, PEN vs ACT); PM 21 con `postman/samples/*` | Pendiente | |
| REQ-B28 | Flujo de atención de un turno | F2-02, F3-03, F4-07 | UT `AttentionManager_Tests` (identificar, completar sin socio, agregar proceso, anular, estados finales); PM 18 | Pendiente | |
| REQ-B29 | Sesión de punto (API) | F2-02, F2-05, F3-03, F4-01 | UT `DeskSessionManager_Tests` (abrir, heartbeat, no asignado, forzar); IT `sp_close_stale_desk_sessions`; PM 18, 19 | Pendiente | |

## N — Notas técnicas obligatorias

| REQ | Título | Tareas | Verificación prevista | Estado | Evidencia |
|---|---|---|---|---|---|
| REQ-N01 | DDD | F0-04 (ADR-001), F2-01, F2-02, F6-05 | INS code-reviewer (entidades ricas, Core sin EF/HTTP); UT de dominio por regla | Pendiente | |
| REQ-N02 | Eliminaciones lógicas | F2-01, F2-03 | UT (`IsDeleted`, `DeleterUserId`); IT índices únicos con o sin filtro | Pendiente | |
| REQ-N03 | Swagger | F1-03 | RM `/swagger` + "Authorize" bearer | Pendiente | |
| REQ-N04 | Entity Framework Core | F2-03 (transversal) | INS (repositorios, `IEntityTypeConfiguration`, migraciones) | Pendiente | |
| REQ-N05 | JWT con claims cifrados (JWE) | F1-03, F0-05 | UT/IT token de 5 partes, `alg/enc`, alterado → 401; RM jwt.io ilegible; INS appsettings sin claves | Pendiente | |
| REQ-N06 | Al menos 1 SP/función | F1-05, F2-05, F5-03 | IT por función; INS `\df fn_*` / `\df sp_*` | Pendiente | |

## UI — Interfaces

| REQ | Título | Tareas | Verificación prevista | Estado | Evidencia |
|---|---|---|---|---|---|
| REQ-UI01 | Login y acceso a la principal | F0-07, F4-01, F4-02 | FE login + `anonymousOnlyGuard`; RM por rol | Pendiente | |
| REQ-UI02 | Recuperar contraseña | F4-02 (+REQ-B24) | RM forgot → Mailpit → reset → login; FE formularios | Pendiente | |
| REQ-UI03 | Validar antes de consumir el servicio | F1-08, F4-02 | FE (`HttpTestingController`: sin request con formulario inválido); RM | Pendiente | |
| REQ-UI04 | Validar datos de entrada | F1-08, F4-02, F4-04, F4-08 | FE validadores del DS; RM mensajes por campo | Pendiente | |
| REQ-UI05 | Bienvenida con datos del usuario | F3-02, F4-03 | PM 20 `Welcome/GetSummary`; RM por rol | Pendiente | |
| REQ-UI06 | Turnos atendidos hoy según rol | F2-05, F3-02, F4-03 | IT `fn_welcome_summary` (Admin 5 / Supervisor 3 / Asesor 2); PM 20; RM | Pendiente | |
| REQ-UI07 | Pendientes de aprobación del Supervisor | F3-02, F4-03 | UT alcance por creador; PM 01, 20; RM Supervisor | Pendiente | |
| REQ-UI08 | Dashboard sólo Admin | F3-06, F4-01, F5-04 | PM 19 (403 Supervisor/Asesor); FE guard; RM URL prohibida | Pendiente | |
| REQ-UI09 | Indicadores de usuarios | F2-05, F3-06, F5-03, F5-04 | IT `fn_dashboard_user_indicators`; PM 20; RM | Pendiente | |
| REQ-UI10 | Indicadores de puntos/asesores/supervisores con fechas | F2-05, F3-06, F5-03, F5-04 | IT `fn_dashboard_desk_indicators` / `fn_dashboard_staff_indicators`; UT `DateRange`; PM 20; RM | Pendiente | |
| REQ-UI11 | Admin: actualizar campos de usuarios | F4-04 | RM Admin; FE formulario | Pendiente | |
| REQ-UI12 | Admin: actualizar estado de usuarios | F4-04 | RM Admin (inactivar, bloquear, aprobar, rechazar, desbloquear) | Pendiente | |
| REQ-UI13 | Carga masiva de usuarios | F5-02, F5-05 | RM con `postman/samples/usuarios-*`; FE `vm-file-upload` | Pendiente | |
| REQ-UI14 | Asignación de turnos (Supervisor) | F4-06 | RM Supervisor (emitir, tablero, reasignar, anular) | Pendiente | |
| REQ-UI15 | Procesos de atención al socio (Asesor) | F4-07, F4-01 | RM Asesor (5 pasos, heartbeat, punto ocupado); FE guard | Pendiente | |
| REQ-UI16 | Socios: actualizar campos | F4-08 | RM Asesor; FE formulario | Pendiente | |
| REQ-UI17 | Socios: actualizar estado | F4-08 | RM Asesor | Pendiente | |
| REQ-UI18 | Carga masiva de socios | F5-02, F5-05 | RM con `postman/samples/socios-*` | Pendiente | |
| REQ-UI19 | Menú desde la BD según rol | F2-04, F2-05, F4-01 | IT `fn_menu_by_user`; FE `MenuService`; RM menú distinto por rol | Pendiente | |
| REQ-UI20 | Menú en sidebar | F4-01 | RM (escritorio y móvil) | Pendiente | |
| REQ-UI21 | Asignación de asesores (Supervisor) | F4-05 | RM Supervisor (tablero, cupo 2, forzar cierre) | Pendiente | |
| REQ-UI22 | Alta de usuarios por Supervisor | F4-04 | RM Supervisor | Pendiente | |
| REQ-UI23 | Mantenimiento de puntos (Admin) | F4-05 | RM Admin | Pendiente | |
| REQ-UI24 | Planes, beneficios y catálogos (Admin) | F4-09 | RM Admin | Pendiente | |

## C — Consideraciones de frontend

| REQ | Título | Tareas | Verificación prevista | Estado | Evidencia |
|---|---|---|---|---|---|
| REQ-C01 | Desarrollo modularizado | F0-07, F4-01…F4-09 | INS estructura `modules/`; `npm run build` (chunks lazy) | Pendiente | |
| REQ-C02 | Las rutas llaman a los módulos | F4-01 | INS `app-routing.module.ts` (`loadChildren`); RM Network | Pendiente | |
| REQ-C03 | Protección de rutas | F0-07, F4-01 | FE `permissionGuard` (con permiso, sin permiso, sin sesión); RM URL prohibida | Pendiente | |
| REQ-C04 | Interceptor (JWT + cabeceras) | F0-07, F1-08 | FE `ApiHeadersInterceptor`, `AuthErrorInterceptor`; RM cabeceras en Network | Pendiente | |
| REQ-C05 | Mensajes de error y éxito | F1-08, F4-* | RM; FE `VmNotifyService` / `VmConfirmService` | Pendiente | |
| REQ-C06 | Loading | F1-08, F4-* | FE `LoadingInterceptor` + `LoadingService`; RM | Pendiente | |
| REQ-C07 | Plantilla de diseño | F1-09, F4-* | RM fidelidad (ui-designer); INS sin clases AdminLTE/BS4 | Pendiente | |

## E — Entrega

| REQ | Título | Tareas | Verificación prevista | Estado | Evidencia |
|---|---|---|---|---|---|
| REQ-E01 | Repositorio y commits | TL (gates G0…G5), F6-07 | INS `git log` (español, sin atribución de IA) | Pendiente | |
| REQ-E02 | Docker comunicado | F0-05, F1-07, F6-01 | INS `docker compose up` en clon limpio; `/health` 200; smoke + newman | Pendiente | |
| REQ-E03 | Serilog CUD | F1-01, F1-02 | UT `EntityChangeLoggingInterceptor`; INS `audit-*.json` sin datos sensibles | Pendiente | |
| REQ-E04 | Serilog errores, alertas y logins | F1-01, F1-02, F1-03 | UT `LogInManager.SaveLoginAttemptAsync`; INS `app-*.log` (Security, CorrelationId) | Pendiente | |
| REQ-E05 | Carpeta AI | F0-03, F6-04 | INS `AI/` + `sync-ai-folder.mjs` | Pendiente | |
| REQ-E06 | Estructura Backend/Frontend | F6-03 | INS README raíz (equivalencia `backend/` = Backend, `frontend/` = Frontend) | Pendiente | |
| REQ-E07 | README de cada proyecto | F6-03 | INS + F6-06 (aceptación en clon limpio siguiendo el README) | Pendiente | |
| REQ-E08 | Scripts de SP/funciones | F1-05, F2-05 | INS `backend/db/StoreProcedure/*.sql` + README; idempotencia (dos ejecuciones) | Pendiente | |
| REQ-E09 | Colección Postman | F3-09, F6-02 | newman en verde (local y docker); INS sin secretos | Pendiente | |

---

## Cobertura por tarea (vista inversa)

| Tarea | REQ cubiertos |
|---|---|
| F0-04 | R01, N01 (documentación base de todos) |
| F0-05 | B07, N05, E02 |
| F0-06 | B03, B04, B06 |
| F0-07 | UI01, C01, C03, C04 |
| F0-08 | R02 |
| F1-01 / F1-02 | B07, E03, E04 |
| F1-03 | B08, B25, N03, N05, E04 |
| F1-04 | B07 |
| F1-05 | N06, E08 |
| F1-06 | B11, B17, B24 |
| F1-07 | E02 |
| F1-08 | B03, B04, B06, B10 a B14, UI03, UI04, C04, C05, C06 |
| F1-09 | C07 (diseño de todas las UI) |
| F2-01 | R01, R02, R13, R14, B10 a B14, B16, N01, N02 |
| F2-02 | R03 a R07, R10 a R12, R14, B01, B02, B04, B05, B08, B09, B11, B14, B15, B19 a B22, B28, B29, N01 |
| F2-03 | R01, R03, R04, R12, B12, B16, B19, N02, N04 |
| F2-04 | R02, R09, B26, UI19 |
| F2-05 | B16, B17, B18, B26, B29, N06, UI06, UI09, UI10, UI19 |
| F2-06 | R03, R04, R12, B17, B26 |
| F3-01 | R09, B23 |
| F3-02 | B01 a B08, B23 a B26, UI05 a UI07 |
| F3-03 | R03 a R07, R09, B15, B18, B23, B28, B29 |
| F3-04 | R08, R12, R13, B09, B10 |
| F3-05 | R10, R11, R14, B19 a B23 |
| F3-06 | UI08 a UI10 |
| F3-07 | B01, B02 (+ permisos por rol de todos los AppServices) |
| F3-08 | (habilita F4; sin REQ propio) |
| F3-09 | B23, E09 |
| F4-01 | R04, B29, UI01, UI08, UI15, UI19, UI20, C01 a C03 |
| F4-02 | B06, B24, UI01 a UI04 |
| F4-03 | B02, UI05 a UI07 |
| F4-04 | B01, B02, UI04, UI11, UI12, UI22 |
| F4-05 | R03, R05, UI21, UI23 |
| F4-06 | R06, B15, UI14 |
| F4-07 | R04, R07 a R11, B20 a B22, B28, UI15 |
| F4-08 | R08, R13, B09, UI04, UI16, UI17 |
| F4-09 | R14, UI24 |
| F5-01 / F5-02 / F5-05 | B27, UI13, UI18 |
| F5-03 / F5-04 | N06, UI08 a UI10 |
| F6-01 | E02 |
| F6-02 | B23, E09 |
| F6-03 | E06, E07 |
| F6-04 | E05 |
| F6-05 | N01 (+ revisión de seguridad transversal) |
| F6-06 | Todos (aceptación fila por fila) |
| F6-07 | E01 |
