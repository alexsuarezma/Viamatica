# Reporte final de QA

Estado al cierre de la fase 5, antes de la aceptación en clon limpio (F6-06). Fuentes: [`AI/TABLERO.md`](../../AI/TABLERO.md) (tablero y bitácora), [`docs/requisitos/trazabilidad.md`](../requisitos/trazabilidad.md) y el código del repositorio.

## 1. Resumen por fase

| Fase | Gate | Resultado | Notas |
|---|---|---|---|
| F0 Fundaciones | G0 aprobado | Secretos fuera de appsettings, `administrador01` sembrado, ESLint y `test:ci`, requisitos (89 REQ), 56 supuestos, 7 ADR, contrato API v0 | `dotnet test` 55/0/0; revisión de código aprobada en 2.ª pasada |
| F1 Transversales | G1 aprobado | Serilog con correlation id, interceptor de auditoría, JWE + `UserSession` + logout, cifrado de campos, ejecutor de funciones SQL, `IBusinessClock`, `/health`, Docker, base del design system, 13 diseños aprobados | 139/139; smoke del API: JWE de 5 partes, token 401 tras logout, JWS falso 401, `audit-*.json` sin datos sensibles |
| F2 Dominio | G2 aprobado | Entidades y VO, managers, configuraciones EF y migración `Gym_Domain`, seed (matriz de permisos, menú, demo, lockout), funciones SQL 01–07, pruebas de integración | 311/311 unitarias; 9/9 de integración; contrato API v1 (errores de negocio → 400, `DateOnly` como `yyyy-MM-dd`, sin SignalR en v1) |
| F3 AppServices | G3 aprobado | AppServices de los 5 módulos, catálogos, NSwag (26 proxies), colección Postman v1 | Pruebas mínimas por decisión del usuario; 315/315; newman 76/76 requests, 84/84 aserciones |
| F4 Pantallas | G4 aprobado | Shell con menú desde la BD, account, bienvenida, usuarios, puntos y asignación, turnos, atención al socio, socios, planes y catálogos | El usuario lo probó en el navegador; pendientes de pulido en §4 |
| F5 Carga masiva y dashboard | G5 aprobado | `ImportController` con MiniExcel, modal de importación, dashboard con `vm-chart` | 317/317 |
| F6 Entrega | En curso | Postman final (`b8def9f`), READMEs y este reporte | Smoke scripts, sincronización de `AI/`, revisión completa, aceptación en clon limpio y commit final pendientes |

## 2. Pruebas

Resultados informados por el TL para la última corrida, todos en verde. Este documento no volvió a ejecutarlos.

| Suite | Resultado | Ubicación |
|---|---|---|
| Unitarias xUnit (InMemory, fakes de los puertos SQL) | **317/317** | `backend/test/StarterKit.Project.Tests` |
| Integración con Testcontainers (`postgres:16-alpine`) | **9/9** | `backend/test/StarterKit.Project.IntegrationTests/Database_Tests.cs` |
| newman local (`postman/local.postman_environment.json`) | **131 requests, 141 aserciones**, 0 fallos | `postman/GimnasioAtencion.postman_collection.json` |
| Frontend (`npm run test:ci`) | Sin cifra registrada en el tablero | `frontend/src/**/*.spec.ts` |

La colección tiene 130 requests en 15 carpetas (de `00 Auth y preparación` a `14 cierre`). La diferencia con 131 probablemente es el `pm.sendRequest` del prerequest que busca el rol Supervisor; no está confirmado.

Pruebas de integración: códigos de turno concurrentes sin repetirse; reinicio diario y por tipo; secuencia agotada; un punto no admite dos sesiones abiertas; asignaciones simultáneas al mismo punto chocan por `xmin`; un socio no tiene dos membresías vigentes; identificación y correo cifrados en reposo; menú por rol; cierre de sesiones de punto abandonadas en UTC.

## 3. Matriz REQ → evidencia

Requisitos principales del enunciado. La columna *Estado* de `trazabilidad.md` sigue en "Pendiente": no se actualizó en los gates. UT = prueba unitaria, IT = integración, PM = carpeta Postman, RM = recorrido manual del usuario en G4.

| REQ | Requisito | Evidencia |
|---|---|---|
| REQ-B01, B02 | CRUD de usuarios por Admin; alta por Supervisor con aprobación | UT `UserAdministrationManager_Tests` (alta ACT del Admin y PEN del Supervisor, aprobar/rechazar, último administrador activo), `AppServicePermissions_Tests.El_supervisor_crea_usuarios_pendientes_y_no_puede_editarlos`; PM 03; RM G4 |
| REQ-B03 a B06 | Nombre de usuario (10–24, letra inicial, 2 números, sólo punto, único) y contraseña | UT `UserValidationRules_Tests`, `UserAdministrationManager_Tests.Reglas_de_usuario_y_contrasena` y `.Duplicados_incluyen_usuarios_eliminados`; FE `vm-validators.spec.ts` |
| REQ-B07 | Contraseña, identificación y correo protegidos | Hash PBKDF2 de ABP; UT `DeterministicAesFieldEncryptor_Tests`, `EncryptedEmail_Tests`; IT `Identificacion_y_correo_se_guardan_cifrados` |
| REQ-B10 a B14 | Socio: identificación 10–13 dígitos, 16 años, dirección 15–120, teléfonos `09`, emergencia distinta | UT `ValueObjects_Tests` (`Identification`, `MobilePhone`), `Member_Tests` (edad mínima, dirección, teléfono de emergencia distinto) |
| REQ-R12 | Socio único por identificación | UT `MembershipManagers_Tests.Socio_unico_y_restauracion_del_eliminado` |
| REQ-B16 a B18 | Código de turno de 7 caracteres, 3 letras + 4 números, secuencia diaria por tipo | UT `ValueObjects_Tests.TicketCode_*`, `AttentionManagers_Tests.Emitir_turnos_con_codigo_diario`; IT códigos concurrentes, reinicio diario, secuencia agotada; función `01_fn_ticket_next_code.sql` |
| REQ-R03, R04 | Máx. 2 asesores por punto; no operan al mismo tiempo | UT `AttentionManagers_Tests.Maximo_2_asesores_activos_por_punto`, `.Sesion_de_punto_exclusiva`, `UserAdministrationManager_Tests.Reactivar_respeta_el_cupo_de_2_asesores_activos`; IT `Un_punto_no_admite_dos_sesiones_abiertas`, `Dos_asignaciones_simultaneas_al_mismo_punto_chocan_por_xmin` |
| REQ-B19 a B22 | Membresías: cambio de plan (REE + CPL con misma fecha fin), cancelación, cambio de forma de pago con quién y cuándo | UT `MembershipManagers_Tests.Cambio_de_plan_cancelacion_y_forma_de_pago`, `.Inscripcion_con_pago_inicial_y_una_sola_vigente`; IT `Un_socio_no_tiene_dos_membresias_vigentes`; PM 10 |
| REQ-B23 | CRUD de las demás tablas | PM 01–10 (rol, userstatus, user, frontdesk, attentiontype/status, userdesk, plan/benefit y catálogos de membresía, member, ticket/attention, membership/payment); UT `AppServicePermissions_Tests.Un_catalogo_de_sistema_no_se_elimina` |
| REQ-B25, N05 | Login, JWT con claims cifrados, logout | UT `AccessTokenFactory_Tests`, `JwtTokenValidation_Tests`, `UserSessionManager_Tests`, `UserSessionAppService_Tests`; PM 00 y 14; smoke de G1 |
| REQ-B24, UI02 | Recuperar contraseña | `AccountAppService` (código de 30 min, revoca sesiones); PM 03 "Recuperar contraseña" (respuesta neutra); RM G4 con Mailpit |
| REQ-B27, UI13, UI18 | Carga masiva de usuarios y socios | UT `UserImportService_Tests`, `MemberImportService_Tests`; PM 11; muestras en `postman/samples/` |
| REQ-N01 a N04, N06 | DDD, borrado lógico, Swagger, EF Core, al menos una función | Estructura `App/{Modulo}/{Recurso}`; `FullAuditedEntity`; `/swagger`; 8 scripts en `backend/db/StoreProcedure/`; UT `SqlPorts_Tests`, `SqlRowMapper_Tests` |
| REQ-UI05 a UI07 | Bienvenida con datos del usuario, turnos atendidos según rol, pendientes del Supervisor | Función `03_fn_welcome_summary.sql`; PM 00 "Bienvenida"; RM G4 |
| REQ-UI08 a UI10 | Dashboard sólo Admin con indicadores y filtro por fechas | UT `AppServicePermissions_Tests.El_admin_no_opera_turnos_y_el_asesor_no_ve_el_dashboard`, `.Rango_de_fechas_invalido`; funciones 04–06; PM 12 y 13; RM G4 |
| REQ-UI19, B26 | Menú desde la BD según rol, en sidebar | IT `El_menu_depende_del_rol`; UT `MembershipManagers_Tests.Menu_sin_ciclos_y_asignacion_completa_por_rol`, `PermissionMatrix_Tests`; PM 00 "Menú del asesor"; RM G4 |
| REQ-C01 a C06 | Modular, rutas que cargan módulos, protección de rutas, interceptor, mensajes, loading | `app-routing.module.ts` con `loadChildren`, `permissionGuard` en cada ruta, FE `interceptors.spec.ts` y `auth-error.interceptor.spec.ts`; RM G4 |
| REQ-E02 | Docker comunicado | `docker-compose.yml`; verificación en clon limpio pendiente (§6) |
| REQ-E03, E04 | Serilog para CUD, errores, alertas e inicios de sesión | UT `EntityChangeLoggingInterceptor_Tests`, `LogInManager_Tests`, `CorrelationIdMiddleware_Tests`; smoke de G1 sobre `app-*.log` y `audit-*.json` |
| REQ-E05 a E09 | Carpeta AI, estructura, READMEs, scripts SQL, Postman | `AI/`, `.claude/`, `README.md`, `backend/README.md`, `frontend/README.md`, `backend/db/StoreProcedure/`, `postman/` |

## 4. Limitaciones y pendientes conocidos

De la bitácora del tablero (F4 y F5), salvo donde se indica:

- **Datos que el API no expone para algunas pantallas:**
  - `UserListDto` no trae el fin del bloqueo temporal;
  - `FrontDeskDto` no trae los nombres de los asesores ni quién ocupa el punto (`DeskOccupied`);
  - `FrontDesk.GetLookup` no indica si un punto tiene asesores.
- **Errores de negocio mostrados dos veces:** aparecen en el diálogo de ABP y también en la alerta en línea de la pantalla.
- **Menús y Sesiones de usuario sin pantalla:** sus ítems están en el menú del Admin (`/app/security/menus`, `/app/security/sessions`), pero no tienen handoff de diseño ni ruta en `security.routes.ts`. Los endpoints `Menu` y `UserSession` sí existen en el API.
- **KPI "Bloqueados" del dashboard:** suma el estado `BLO` y el bloqueo temporal por intentos (lockout), por lo que un usuario puede contarse dos veces.
- **Specs del design system:** los componentes `vm-*` de F4 y F5 no tienen spec propio y `docs/design/design-system.md` sólo los nombra. Su API quedó documentada en `.claude/skills/design-system/SKILL.md`.
- **Datos de prueba en la BD local del TL** (no afectan a Docker): usuarios y socios importados en F5 y 7 jobs de correo reintentando sin SMTP.
- **`trazabilidad.md`:** las columnas *Estado* y *Evidencia* no se completaron en los gates. La §3 de este reporte las resume.

## 5. Riesgos de seguridad pendientes

- **Rotar las credenciales y la frase de paso expuestas en el commit `0af74fa`**, además de los valores locales de `appsettings.Development.json` derivados de ellas. Sigue pendiente del usuario según el tablero y `docs/operacion/configuracion.md`.
- `/swagger` queda accesible por nginx en `Production` porque el enunciado lo pide. En un despliegue real conviene restringirlo ([`docs/operacion/docker.md`](../operacion/docker.md)).
- La revisión de seguridad F6-05 se hizo y sus hallazgos altos y medios se corrigieron (commit `5eba177`). Quedan hallazgos bajos: `GetTickets`, `GetAttentions` y `GetPayments` sin tope de `MaxResultCount` ni rango de fechas; los turnos de días pasados todavía se pueden operar; el heartbeat de la sesión de punto sólo corre en la pantalla de atención; el Supervisor fija la contraseña de usuarios que luego aprueba el Admin.

## 6. Aceptación en clon limpio (Docker)

Hecho en F6-06 (rol DevOps) sobre un clon limpio de `feat/F6-entrega` con `.env` creado desde `.env.example`:

| Paso | Resultado |
|---|---|
| `docker compose up -d --build` | 5 imágenes construidas (postgres, migrator, api, web, mailpit); `frontend/Dockerfile` ya usa `npm ci` sin workaround |
| Migrator | sale con código 0: migraciones, seed y funciones SQL |
| API | contenedor `healthy` (`/health` 200) |
| `scripts/smoke.ps1` | 6/6 comprobaciones OK |
| `scripts/run-postman.ps1` (newman) | 131 requests, 141 aserciones, 0 fallos |
| Logs (`app-*.log`, `audit-*.json`) | sin correos, identificaciones, contraseñas, hashes ni valores `enc:v1:` |

Tras las correcciones de F6-05 se repitió newman contra el API local: 131/141, 0 fallos; `dotnet test` 317/317.
