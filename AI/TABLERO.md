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
| G0 | TL | Gate: build/test/lint + CR + aprobación del usuario | Esperando aprobación del usuario | CR 2ª pasada APROBADO; dotnet test 55/0/0; lint 0 errores; build OK; test:ci 4/4 |
| F0-08b | DB | Correcciones G0: tests del seed (idempotencia, renombre, contraseña inválida, admin host), contraseña inyectada desde la config del proceso, SecurityStamp al renombrar, `CopyToPublishDirectory=Never` | Hecho | tests 55/0/0; publish sin appsettings.Development.json; TL: Web.Host arranca (swagger 200) y login administrador01 OK, admin/123qwe rechazado |

## Fase 1 — Transversales

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F1-01 | BE | Serilog + correlation id | Pendiente | |
| F1-02 | BE | Interceptor CUD + logs de login | Pendiente | |
| F1-03 | BE | JWE + `UserSession` + Logout + bearer en Swagger | Pendiente | |
| F1-04 | DB | Cifrado de campos + migración + re-cifrado | Pendiente | |
| F1-05 | DB | Ejecutor de SP + `StoredProcedureCreator` + README SP | Pendiente | |
| F1-06 | BE | `IBusinessClock`, `/health`, SMTP, CORS por env | Pendiente | |
| F1-07 | DO | Dockerfiles + compose + nginx (exigir `DOTNET_ENVIRONMENT`/`ASPNETCORE_ENVIRONMENT` explícitos: el Migrator asume Development si faltan) | Pendiente | |
| F1-08 | FE | Base design system + interceptores + `LoadingService` | Pendiente | |
| F1-09 | UX | Diseños de todas las pantallas + handoffs (aprobación del usuario) | Pendiente | |
| G1 | TL | Gate | Pendiente | |

## Fase 2 — Dominio, migraciones, semillas

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F2-01 | BE | Entidades, VO, User extendido, roles, permisos + matriz, localización | Pendiente | |
| F2-02 | BE | Managers + tests de dominio (incluye: impedir borrar/desactivar/quitar rol Admin al último administrador activo — ABP sólo protegía al usuario `admin`) | Pendiente | |
| F2-03 | DB | Configuraciones EF + migración `Gym_Domain` | Pendiente | |
| F2-04 | DB | Seeds (catálogos, matriz, menú, demo, lockout) | Pendiente | |
| F2-05 | DB | SQL 01–07 + `Sql*` + fakes | Pendiente | |
| F2-06 | QA | IntegrationTests (Testcontainers) | Pendiente | |
| G2 | TL | Gate + contrato API v1 | Pendiente | |

## Fase 3 — AppServices

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F3-01 | BE | `CatalogAppServiceBase` + inputs comunes | Pendiente | |
| F3-02 | BE | Security (incluye mover reglas y mensajes en inglés sin `L()` de `UserAppService` a `UserAdministrationManager`) | Pendiente | |
| F3-03 | BE | Attention | Pendiente | |
| F3-04 | BE | Members | Pendiente | |
| F3-05 | BE | Memberships | Pendiente | |
| F3-06 | BE | Dashboard | Pendiente | |
| F3-07 | QA | Tests AppServices + permisos por rol | Pendiente | |
| F3-08 | FE | NSwag + `service-proxy.module.ts` | Pendiente | |
| F3-09 | QA | Postman v1 + newman | Pendiente | |
| G3 | TL | Gate | Pendiente | |

## Fase 4 — Pantallas

| ID | Resp. | Pantalla | Estado | Evidencia |
|---|---|---|---|---|
| F4-01 | FE | Shell (menú BD, guards, logout API, badge sesión de punto) | Pendiente | |
| F4-02 | FE | Account (login, forgot, reset) | Pendiente | |
| F4-03 | FE | Bienvenida | Pendiente | |
| F4-04 | FE | Usuarios | Pendiente | |
| F4-05 | FE | Puntos + asignación de asesores | Pendiente | |
| F4-06 | FE | Turnos | Pendiente | |
| F4-07 | FE | Atención al socio | Pendiente | |
| F4-08 | FE | Socios | Pendiente | |
| F4-09 | FE | Planes y catálogos | Pendiente | |
| G4 | TL | Gate (QA por rol + fidelidad UX + CR) | Pendiente | |

## Fase 5 — Carga masiva y dashboard

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F5-01 | BE | Import MiniExcel + controller + plantillas | Pendiente | |
| F5-02 | FE | Modales de importación | Pendiente | |
| F5-03 | DB | SP del dashboard + índices | Pendiente | |
| F5-04 | FE | Pantalla dashboard | Pendiente | |
| F5-05 | QA | Tests de importación + muestras | Pendiente | |
| G5 | TL | Gate | Pendiente | |

## Fase 6 — Entrega

| ID | Resp. | Tarea | Estado | Evidencia |
|---|---|---|---|---|
| F6-01 | DO | Smoke scripts | Pendiente | |
| F6-02 | QA | Postman final + reporte final | Pendiente | |
| F6-03 | DW | READMEs | Pendiente | |
| F6-04 | TL | Sincronizar `AI/` | Pendiente | |
| F6-05 | CR | Revisión completa + `/security-review` | Pendiente | |
| F6-06 | QA | Aceptación en clon limpio | Pendiente | |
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
