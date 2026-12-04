# ADR-004 — Funciones PostgreSQL vía `IStoredProcedureExecutor` con despliegue embebido

- **Estado:** Aceptado (plan aprobado, 2026-12-04)
- **Requisitos:** REQ-N06 (obligatorio), REQ-E08, REQ-B17, REQ-B26, REQ-UI06, REQ-UI09, REQ-UI10

## Contexto

El enunciado exige "Usar Stored Procedures o Funciones (Al menos 1)" y adjuntar sus scripts.

Hay tres trabajos que encajan bien en SQL:

- el **contador diario atómico** del código de turno;
- el **menú por rol con ancestros** (CTE recursivo);
- los **agregados del dashboard y la bienvenida** (conteos y promedios por rango de fechas).

Npgsql 7+ traduce `CommandType.StoredProcedure` en `CALL nombre(...)`. Eso falla con `FUNCTION`s que devuelven valores. Además, las llaves `{ }` del cuerpo plpgsql rompen `ExecuteSqlRaw`, que las interpreta como parámetros de formato.

## Decisión

1. **Scripts versionados** en `backend/db/StoreProcedure/NN_fn_*.sql` (o `NN_sp_*.sql` para `PROCEDURE`):
   - `CREATE OR REPLACE`, idempotentes;
   - parámetros `p_snake_case`, columnas de salida `snake_case`;
   - `STABLE` para lecturas;
   - sólo parámetros, nunca SQL dinámico concatenado.
   - Catálogo: `01_fn_ticket_next_code`, `02_fn_menu_by_user`, `03_fn_welcome_summary`, `04_fn_dashboard_user_indicators`, `05_fn_dashboard_desk_indicators`, `06_fn_dashboard_staff_indicators`, `07_sp_close_stale_desk_sessions`. Se documentan en `backend/db/StoreProcedure/README.md`.
2. **Puerto agnóstico en Core:** `IStoredProcedureExecutor` (`QueryAsync<T>`, `ScalarAsync<T>`, `QueryTableAsync`, `ExecuteProcedureAsync`, `ExecuteScriptAsync`) + `DbParam` + constantes `StoredProcedureNames`. El dominio consume **puertos de negocio** (`ITicketCodeGenerator`, `IMenuQueries`, `IWelcomeQueries`, `IDashboardQueries`), nunca el ejecutor directamente.
3. **Implementación** `StoredProcedureExecutor` (EntityFrameworkCore):
   - Arma `SELECT * FROM fn_x(p_a => @p_a, …)` para funciones y `CALL sp_x(…)` para procedimientos. **Nunca** usa `CommandType.StoredProcedure`.
   - Se une a la **conexión y transacción de la UoW** (`IDbContextProvider` + `Database.CurrentTransaction`), así que el SQL y los `SaveChanges` del caso de uso son atómicos.
   - El mapper ignora mayúsculas y `_`, y convierte `DateOnly`, `decimal`, `bigint`→`long` y enums. El timeout sale de `App:CommandTimeout`.
   - Las excepciones `P0001` con mensaje de negocio (p. ej. `TICKET_SEQUENCE_EXHAUSTED`) se traducen a `UserFriendlyException(L(...))` en el adaptador.
4. **Despliegue embebido.**
   - Los `.sql` se incluyen como `EmbeddedResource` (link) en el csproj de EF.
   - `StoredProcedureCreator`, invocado desde `SeedHelper`, los ejecuta en orden por nombre con `NpgsqlCommand` crudo y sólo si el proveedor es Npgsql (las pruebas InMemory lo saltan).
   - Corre en el Migrator, al arrancar Web.Host y en Docker. Los Dockerfiles copian `backend/db/`.
5. **Pruebas.** Unitarias con fakes de los puertos. Integración con Testcontainers (PostgreSQL 16) sobre las funciones reales.

## Consecuencias

- **+** Cumple con holgura el requisito (7 objetos) y deja los scripts como entregable legible.
- **+** La lógica de concurrencia del contador y los agregados pesados corren en la BD, donde son atómicos y eficientes.
- **+** Si el SQL cambia, el código de dominio no se entera (puertos).
- **−** Hay lógica en dos lenguajes. Se mitiga con funciones pequeñas, README y pruebas de integración.
- **−** Las funciones dependen de los nombres físicos de tablas y columnas de EF (`"Tickets"."BusinessDate"`). Renombrar una columna exige actualizar el SQL; las pruebas de integración lo detectan.
- **−** Si cambia el tipo de retorno de una función, el script debe hacer `DROP FUNCTION IF EXISTS` antes del `CREATE OR REPLACE`.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| `CommandType.StoredProcedure` | Npgsql 8 lo convierte en `CALL` y falla con funciones. |
| SQL de funciones dentro de migraciones EF (`migrationBuilder.Sql`) | Una función cambiada exige una migración nueva, y el script no queda como archivo adjunto legible. `CREATE OR REPLACE` en el seed es idempotente y más simple. |
| `ExecuteSqlRaw` para desplegar | Las llaves de plpgsql rompen el formateo de parámetros. |
| Todo en LINQ (sin SQL) | No cumple el requisito obligatorio. El contador diario concurrente sería más frágil (MAX+1). |
| Dapper como ejecutor | Una dependencia más para lo que ADO.NET + Npgsql ya resuelven. |
