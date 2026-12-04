# F0-04 requisitos, ADRs y contrato API

- **Fecha:** 2026-12-04T18:28:33.647Z
- **Agente:** `solution-architect`
- **Modelo (override):** opus
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Eres el agente **solution-architect** del equipo del proyecto Viamatica (repo en `E:\9.4.2 - copia`). Antes de nada lee y sigue tu definición de rol: `E:\9.4.2 - copia\.claude\agents\solution-architect.md`. Los skills del proyecto están en `E:\9.4.2 - copia\.claude\skills\<nombre>\SKILL.md`: léelos con Read (no con la herramienta Skill): `convenciones-proyecto`, `ddd-backend`, `equipo-agentes`, `stored-procedures`, `seguridad-y-logging`.

## Tarea F0-04 (Fase 0 — Fundaciones)

Fuentes obligatorias:
- Enunciado: `E:\9.4.2 - copia\prueba-netcore-angular.md` (léelo completo, cada viñeta importa).
- Plan aprobado por el usuario: `E:\9.4.2 - copia\AI\PLAN-DESARROLLO.md` (decisiones, modelo de dominio, reglas, SPs, API, fases). **No cambies decisiones aprobadas**; si ves un hueco o contradicción, regístralo como supuesto o como pregunta abierta en tu reporte.
- `E:\9.4.2 - copia\CLAUDE.md` y el código actual de `backend/src` (Users, Roles, Authorization, `UserValidationRules`) para no contradecir lo existente.

Entregables (sólo en `E:\9.4.2 - copia\docs\`, en español):

1. `docs/requisitos/criterios-aceptacion.md` — **todos** los requisitos del enunciado como REQ-xx agrupados (R = reglas/esquema, B = backend, UI = pantallas, C = consideraciones de frontend, E = entrega, N = notas), cada uno con: descripción, rol(es), criterios Dado/Cuando/Entonces verificables, y prioridad. Incluye las reglas de usuario (usuario 10–24, empieza con letra, ≥2 dígitos, sólo "." como especial; contraseña 10–30 con mayúscula, minúscula, dígito y especial, sin espacios), socio (identificación 10–13 dígitos, celular `09` + 8 dígitos, edad ≥ 16, dirección 15–120, teléfono de emergencia ≠ celular), código de turno de 7 caracteres (tipo de 3 letras + 4 dígitos, secuencia diaria por tipo), máx. 2 asesores por punto, nunca dos usuarios a la vez en un punto, etc. Revisa el enunciado para no omitir nada.
2. `docs/requisitos/supuestos.md` — los supuestos del plan (un asesor = un punto, Ticket 1:N Attention, estado CPL, 15 min de heartbeat, America/Guayaquil, socios sin login, Admin sin Atención/Socios, etc.) y cualquier otro que necesites, cada uno con justificación.
3. `docs/requisitos/trazabilidad.md` — matriz REQ → tarea(s) del tablero (IDs F0..F6 de `AI/TABLERO.md`) → verificación prevista (test unitario / integración / Postman / recorrido manual) → estado (Pendiente).
4. `docs/arquitectura/modelo-dominio.md` — diagrama mermaid `classDiagram` o `erDiagram` de todas las entidades (las 16 tablas del enunciado + soporte: UserSession, DeskSession, TicketSequence, MembershipPaymentMethodChange, Menu, RoleMenu), tabla de mapeo "tabla del enunciado → entidad/clase/tabla física" (nombres en inglés), agregados y sus invariantes, value objects, catálogos con sus códigos semilla, y qué manager aplica cada regla.
5. `docs/arquitectura/arquitectura.md` — capas ABP (Core, Application, EntityFrameworkCore, Web.Core, Web.Host, Migrator), dependencias, puertos/adaptadores, flujo de una request (JWE → AppService → manager → repo/SP), estructura de carpetas `{Modulo}/{Recurso}` en backend y frontend, despliegue Docker (postgres, migrator, api, web/nginx, mailpit), diagrama mermaid.
6. ADRs en `docs/arquitectura/adr/` con formato (Estado, Contexto, Decisión, Consecuencias, Alternativas consideradas):
   - ADR-001 DDD sobre ABP (agregados, managers, AppServices delgados)
   - ADR-002 Contraseña con hash PBKDF2 vs cifrado reversible; correo e identificación con AES-256 determinístico (y sus límites: sólo igualdad)
   - ADR-003 JWT con claims cifrados (JWE A256KW + A256CBC-HS512) y sesiones revocables
   - ADR-004 Funciones PostgreSQL vía `IStoredProcedureExecutor` (SELECT, nunca CommandType.StoredProcedure), despliegue embebido
   - ADR-005 Generación del código de turno con `TicketSequences` + `INSERT … ON CONFLICT … RETURNING` dentro de la UoW
   - ADR-006 Exclusividad de punto de atención (índices únicos parciales en DeskSession + concurrencia optimista `xmin` en FrontDesk)
   - ADR-007 Frontend Angular 18 zoneless + design system `vm-*` + menú desde BD
   - `docs/arquitectura/adr/README.md` índice.
7. `docs/api/contrato-api.md` v0 — por módulo (Security, Attention, Members, Memberships, Dashboard) cada AppService con sus métodos, ruta ABP (`/api/services/app/{Servicio}/{Metodo}`), verbo, DTO de entrada/salida (campos y tipos), permiso requerido y roles que lo tienen; más `TokenAuth` (Authenticate, Logout), recuperación de contraseña e `ImportController`. Incluye la **matriz rol → permiso** completa (árbol `Pages.{Modulo}.{Recurso}[.Create|.Edit|.Delete|.Approve|.ChangeStatus|.Import]` + `Pages.Dashboard`), con el Admin sin permisos de Atención ni Socios.

## Restricciones
- Escribe **sólo** en `E:\9.4.2 - copia\docs\`. No toques código, CLAUDE.md, `.claude/` ni `AI/`.
- Nada de git commit/push.
- No inventes funcionalidades fuera del enunciado/plan sin marcarlas como supuesto.

## Reporte final (obligatorio, como tu último mensaje)
```
## Resultado F0-04 — Estado: DONE | PARTIAL | BLOCKED
Archivos tocados: …
Conteo: N REQ (por grupo), M supuestos, 7 ADRs
Huecos / contradicciones del plan detectados: …
Preguntas abiertas para el usuario: …
```
