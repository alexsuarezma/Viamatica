# ADR-006 — Exclusividad del punto de atención: índices únicos parciales en `DeskSession` y concurrencia optimista `xmin` en `FrontDesk`

- **Estado:** Aceptado (plan aprobado, 2026-12-04)
- **Requisitos:** REQ-R03, REQ-R04, REQ-B29

## Contexto

Regla del enunciado: "Cada punto de atención es manejado por un **máximo de 2 usuarios asignados**, y los 2 usuarios **no pueden acceder ni realizar actividades en el punto al mismo tiempo**". Hay dos invariantes distintos:

1. **Cardinalidad de asignación.** Como máximo 2 asesores `ACT` asignados por punto (S-23), y un asesor en un solo punto (S-22).
2. **Exclusividad temporal.** Un punto con una sola sesión activa, y un usuario con una sola sesión activa.

Validar en código ("contar y luego insertar") no basta: dos peticiones concurrentes pueden pasar la validación a la vez.

## Decisión

### 1. Exclusividad temporal con `DeskSession` + índices únicos parciales

- Entidad `DeskSession(DeskId, UserId, StartTime, LastHeartbeatTime, EndTime, EndReason)`.
- Índices:
  ```sql
  CREATE UNIQUE INDEX "UX_DeskSessions_Desk_Open" ON "DeskSessions" ("DeskId") WHERE "EndTime" IS NULL;
  CREATE UNIQUE INDEX "UX_DeskSessions_User_Open" ON "DeskSessions" ("UserId") WHERE "EndTime" IS NULL;
  ```
- `DeskSessionManager.OpenAsync`:
  1. cierra antes las sesiones del punto o del usuario sin heartbeat hace más de 15 min (`ABN`);
  2. valida que el usuario esté asignado al punto, que el punto esté activo y que el usuario sea `ACT`;
  3. inserta.
  
  Si otra transacción ganó la carrera, PostgreSQL lanza una violación de unicidad (`23505`) que se traduce a `DeskOccupied` / `UserHasOpenDeskSession`.
- Ciclo de vida:
  - heartbeat cada 60 s;
  - cierre por logout (`LOG`), normal (`CLO`) o forzado por Supervisor (`FRC`);
  - `PeriodicBackgroundWorker` → `CALL sp_close_stale_desk_sessions(15)` (`ABN`).
- Cada operación de atención llama a `DeskSessionManager.EnsureActiveAsync(userId, deskId)`.

### 2. Cardinalidad con agregado `FrontDesk` + `xmin`

- `FrontDesk` es la raíz del agregado y `UserDesk` es su hijo. `FrontDesk.AssignAdvisor(...)` valida el cupo (2 asesores `ACT`), y `FrontDeskManager` valida que el asesor no tenga otro punto.
- `xmin` (columna de sistema de PostgreSQL) se configura como token de concurrencia (`IsRowVersion()` de Npgsql).
- **Importante:** `xmin` sólo detecta conflictos si la **fila de `FrontDesks` se actualiza**. Agregar un `UserDesk` no modifica la raíz por sí solo. Por eso `AssignAdvisor`/`UnassignAdvisor` **modifican la raíz** (`LastAssignmentTime = now`). Así EF emite `UPDATE "FrontDesks" … WHERE "Id" = @id AND xmin = @original`, y la segunda transacción concurrente recibe `DbUpdateConcurrencyException`, que se traduce a `DeskConcurrentModification` ("el punto cambió, recargue").
- Respaldo: índice único parcial `UserDesks(UserId) WHERE NOT "IsDeleted"`, para que un asesor no quede asignado a dos puntos aunque falle el dominio.
- Al reactivar un asesor (`INA/BLO → ACT`), `UserAdministrationManager` vuelve a validar el cupo de su punto (S-23).

## Consecuencias

- **+** Las garantías las da la BD: ninguna carrera deja dos sesiones abiertas en un punto ni tres asesores asignados.
- **+** Funciona con varias instancias de la API.
- **+** Las sesiones abandonadas no bloquean el punto para siempre (15 min).
- **−** El usuario ve un error de concurrencia, poco frecuente, que lo obliga a recargar el tablero.
- **−** `xmin` es propio de PostgreSQL; las pruebas InMemory no lo simulan. La concurrencia se cubre en integración con Testcontainers.
- **−** Durante los 15 min de tolerancia, un navegador cerrado sin logout sigue "ocupando" el punto. El Supervisor puede forzar el cierre.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Validar sólo en código (contar y luego insertar) | Condición de carrera. |
| `SELECT … FOR UPDATE` sobre el punto | Funciona, pero requiere SQL explícito en el manager y bloqueo pesimista. `xmin` + índices es más simple con EF. |
| Trigger que cuente asesores | Lógica de negocio escondida en la BD, difícil de probar y de localizar en los mensajes. |
| Columna `CurrentUserId` en `FrontDesk` | Mezcla estado operativo con datos maestros y pierde el historial de sesiones que necesita el dashboard. |
| Bloqueo en memoria / SignalR de presencia | No sobrevive a reinicios ni a varias instancias. La BD sigue haciendo falta como fuente de verdad. |
