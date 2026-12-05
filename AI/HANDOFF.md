# Handoff de sesión — continuar el desarrollo (Claude Code → kiro-cli)

> Estado al **2026-12-04**, al cerrar el gate **G1**. Léelo primero en cualquier sesión nueva,
> junto con `CLAUDE.md` (reglas del repo), `AI/PLAN-DESARROLLO.md` (plan aprobado) y `AI/TABLERO.md` (tablero y bitácora).

## 1. Dónde estamos

| Fase | Estado |
|---|---|
| F0 Fundaciones | ✅ integrada en `developer` (merge `b3e0286`) |
| F1 Infraestructura transversal | ✅ integrada en `developer` (merge `1d21c6f`, + `6c91680`, `c1cd43e`) |
| F2 Dominio, migraciones, semillas | ⏭️ **siguiente** — nada empezado |
| F3–F6 | pendientes |

- Rama de trabajo: **`developer`** (sin push; `origin` = GitHub del usuario). Árbol limpio.
- Ramas locales de fase: `feat/F0-fundaciones`, `feat/F1-transversales` (ya fusionadas; se pueden borrar).
- Verificación al cerrar G1: `dotnet build` OK, **139/139** tests; smoke real del API (login → JWE de 5 partes, logout → mismo token 401, JWS falso 401, `/health` 200, audit sin datos sensibles).
- **No verificado con todo integrado:** build del frontend en la copia principal (hace falta `npm ci` porque se quitó `ngx-pagination`) y `docker compose up` (DevOps lo probó antes de integrar Serilog y `/health`).

### Qué existe ya (F1)
- **Logging:** Serilog (`App_Data/Logs/app-*.log`, `audit-*.json`), `CorrelationIdMiddleware`, `EntityChangeLoggingInterceptor` (escribe al completar la UoW, omite sensibles), logs de login categoría `Security`, `UseForwardedHeaders` (`App:ForwardedHeaders:KnownNetworks`).
- **Auth:** JWE (HS256 + A256KW/A256CBC-HS512) en `AccessTokenFactory` / `JwtTokenValidation`; `UserSession` (+ migración `AddUserSessions`), `POST api/TokenAuth/Logout`, `UserSessionAppService` (GetAll, Revoke), caché de revocación 1 min absoluta.
- **Datos:** `IFieldEncryptor` / `DeterministicAesFieldEncryptor` (SIV autenticado, prefijo `enc:v1:`, columnas 1100), `IsEncrypted()` en EF, `SensitiveDataEncryptionMigrator` con testigo de clave en `Settings` (`Viamatica.EncryptionKeyCheck`), `AuditLogSanitizer`; `IStoredProcedureExecutor` + `StoredProcedureCreator` + `backend/db/StoreProcedure/00_fn_health_check.sql`.
- **Shared:** `IBusinessClock` (America/Guayaquil) + `FakeBusinessClock` (aún no registrado en `ProjectTestModule`), `/health`, SMTP por `Smtp:*`, CORS por `App:CorsOrigins`.
- **Docker:** `docker-compose.yml` (postgres, migrator, api, web nginx, mailpit; subred fija `172.28.0.0/16`), `docs/operacion/docker.md`.
- **Frontend:** design system `frontend/src/shared/design-system/` (`vm-*`), interceptores (`ApiHeaders`, `Loading`, `AuthError`), 401 centralizado con `returnUrl` seguro, página interna `/app/design-system`.
- **Diseño:** 13 pantallas **aprobadas** en el canvas "Rediseño login y backoffice — Viamatica" (`https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2`); handoffs en `docs/design/pantallas/*.md`; componentes nuevos propuestos en `docs/design/componentes-propuestos-f1.md`.

## 2. Siguiente paso: Fase 2 (ver `AI/PLAN-DESARROLLO.md` §2, §3 y §7, y `docs/arquitectura/modelo-dominio.md`)

| ID | Rol | Tarea |
|---|---|---|
| F2-01 | backend | Entidades, VO (`Identification` con `[0-9]` o `RegexOptions.ECMAScript`, `MobilePhone`, `EmergencyContact`), `User` extendido (Identification cifrada, StatusId, aprobación), roles estáticos Admin/Supervisor/Asesor, árbol **completo** de permisos + `RolePermissionMatrix` (incluir `Pages.Security.UserSessions[.ChangeStatus]` sólo Admin), localización en ambos XML |
| F2-02 | backend | Managers + tests de dominio por regla (incluye: proteger al último administrador activo) |
| F2-03 | database | `Configurations/{Modulo}/*`, índices parciales/únicos, checks, `xmin`, migración `Gym_Domain`; `User.Identification` con `.IsEncrypted()` y agregarla al migrador de cifrado |
| F2-04 | database | Seeds: catálogos, `RolePermissionSyncBuilder` (reemplaza el "grant all"), menú, demo, lockout 5/900 s |
| F2-05 | database | SQL 01–07 + implementaciones `Sql*` de los puertos + fakes |
| F2-06 | qa | IntegrationTests con Testcontainers (turnos concurrentes, reinicio diario, `DeskSession` exclusiva, menú por rol, máx. 2 asesores; también UoW real del interceptor de auditoría) |

Orden sugerido (modo ahorro, máx. 2 en paralelo): **F2-01 → (F2-02 ∥ F2-03) → F2-04 + F2-05 → F2-06 → G2** (contrato API v1).

### Pendientes arrastrados (anotados en el tablero)
- F3-02: mover reglas/mensajes de `UserAppService` a `UserAdministrationManager`; cablear `UserSessionManager.RevokeAllAsync` al pasar a INA/BLO/REC, eliminar o restablecer contraseña.
- F3-03: `TokenAuth/Logout` debe cerrar también la `DeskSession`.
- Arquitecto: alinear `docs/api/contrato-api.md` §3.5 y `modelo-dominio.md` con `UserSession : Entity<Guid>` y `Jti`/`LoginTime`; ADR-002 y skill `seguridad-y-logging` dicen 512 → ahora 1100; ADR-004 todavía lista `ExecuteScriptAsync` (eliminado).
- F3-08: regenerar NSwag (hay endpoints nuevos: `UserSession`, `TokenAuth/Logout`).
- FE: `frontend/Dockerfile` aún tiene el workaround de binarios linux; el lock ya los trae → probar `npm ci` en Docker y quitarlo.

## 3. Reglas que no se negocian (resumen; detalle en `CLAUDE.md` y `.claude/skills/`)
- **Commits sin atribución de IA** (nunca `Co-Authored-By`, "Generated with…"). Formato `tipo(alcance): resumen` en español + `Tarea: Fx-yy`. **No commitear ni pushear sin que el usuario lo pida** o apruebe el gate.
- Integración: rama de fase local `feat/Fx-…` con un commit por tarea; merge `--no-ff` a `developer` sólo al aprobar el gate.
- **Secretos sólo por variables de entorno**; nunca imprimirlos; nunca versionar `appsettings.Development.json`, `.env`.
- Nunca editar migraciones aplicadas ni `service-proxies.ts` a mano; funciones SQL con `SELECT`, nunca `CommandType.StoredProcedure`.
- Admin **sin** Atención ni Socios (salvo CRUD de puntos y catálogos); sólo ACT cuentan para el máx. 2 asesores; job diario marca VEN; sesión de punto sólo para tomar/atender turnos. Ver decisiones al final de `docs/requisitos/supuestos.md`.
- **Modo ahorro** (pedido del usuario): máx. 2 ejecutores en paralelo, una revisión por tarea, tests dentro de cada tarea, QA en el gate, prompts y reportes cortos.

## 4. Entorno local
- `backend/src/StarterKit.Project.{Web.Host,Migrator}/appsettings.Development.json` (ignorados) ya tienen `Encryption:Key` y `Authentication:JwtBearer:EncryptionKey`. **La BD local está cifrada con esa `Encryption:Key`: si se pierde, los correos quedan ilegibles y el Migrator aborta.**
- Sin perfil de lanzamiento, definir `ASPNETCORE_ENVIRONMENT=Development`. Para otro puerto: `Kestrel__Endpoints__Http__Url=http://localhost:NNNN` (el `appsettings.json` fija 44311).
- **Disco C: al 100 %**: liberar antes de compilar (`dotnet nuget locals all --clear`, `npm cache clean --force`, `%TEMP%`); mientras, usar `TEMP`/`TMP` en `E:\tmp`.
- Pendientes del usuario: rotar credenciales del commit `0af74fa`; borrar la BD de pruebas `ViamaticaDB_f103`; borrar los worktrees viejos `.claude/worktrees/agent-*` (ignorados, todos ya integrados).

## 5. Cómo trabajar con kiro-cli
- Los **steering files** en `.kiro/steering/` cargan este contexto automáticamente (apuntan a `CLAUDE.md`, el plan, el tablero y este handoff).
- Los **roles** del equipo están en `.claude/agents/*.md` y los **skills** en `.claude/skills/*/SKILL.md`: son Markdown plano; úsalos como instrucciones (p. ej. "actúa como `.claude/agents/backend-developer.md` y sigue `.claude/skills/ddd-backend/SKILL.md`").
- El registro automático de prompts (`AI/prompts/`) lo hacían hooks de Claude Code (`.claude/settings.json`); en kiro-cli no corre solo: anota los prompts relevantes a mano en `AI/prompts/usuario/` o en la bitácora del tablero, para el entregable "skills y prompts usados".
- Al terminar cada tarea: actualizar `AI/TABLERO.md` y, al final del proyecto, `node AI/scripts/sync-ai-folder.mjs`.
