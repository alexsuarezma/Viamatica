# Funciones y procedimientos PostgreSQL

Scripts versionados que se despliegan automáticamente (recursos embebidos en el proyecto EF) por
`StoredProcedureCreator`: en el Migrator, al arrancar Web.Host y en Docker. Ver ADR-004.

## Convenciones

- Nombre de archivo `NN_fn_{nombre}.sql` (funciones) o `NN_sp_{nombre}.sql` (`PROCEDURE`). Se ejecutan en orden por nombre.
- `CREATE OR REPLACE` (idempotente). Si cambia el tipo de retorno: `DROP FUNCTION IF EXISTS ...;` antes.
- Parámetros `p_snake_case`; columnas de salida `snake_case` (el mapper las convierte a PascalCase).
- Tablas y columnas de EF entre comillas dobles (`"Tickets"`), filtrando `NOT "IsDeleted"`.
- `STABLE` para lecturas; `VOLATILE` si escribe. Sin SQL dinámico concatenado.
- Errores de negocio: `RAISE EXCEPTION 'CODIGO' USING ERRCODE = 'P0001';` (el puerto lo traduce).
- Se invocan con `SELECT * FROM fn(p_x => @p_x)` (o `CALL sp(...)`); nunca `CommandType.StoredProcedure`.
- Cada script nuevo: constante en `StoredProcedureNames`, puerto de dominio + implementación `Sql*`, fake para tests,
  test de integración y una fila en el catálogo.

## Catálogo

| Script | Firma | Propósito | Consumidor |
|---|---|---|---|
| `00_fn_health_check.sql` | `fn_health_check() -> (server_time, db_version)` | Prueba del pipeline de despliegue/ejecución | pruebas, diagnóstico |
| `01_fn_ticket_next_code.sql` | `fn_ticket_next_code(p_attention_type_id varchar, p_business_date date) -> varchar` (`AAA9999`) | Siguiente número por tipo y fecha de negocio (S-30), UPSERT con bloqueo de fila en `TicketSequences`. Pasado 9999 no escribe y lanza `TICKET_SEQUENCE_EXHAUSTED` (P0001); argumentos inválidos, `TICKET_INVALID_ARGUMENTS` (22023) | `SqlTicketCodeGenerator` (`ITicketCodeGenerator`) |
| `02_fn_menu_by_user.sql` | `fn_menu_by_user(p_user_id bigint) -> (id, parent_id, name, route, icon, permission_name, sort_order)` | Ítems activos de los roles del usuario más sus ancestros, sin duplicados; un padre inactivo o borrado oculta a sus hijos. Lista plana ordenada por padre y orden | `SqlMenuQueries` (`IMenuQueries`) |
| `03_fn_welcome_summary.sql` | `fn_welcome_summary(p_user_id bigint, p_business_date date) -> (scope, attended_tickets_today, pending_approvals_count, recent_rejections_count, assigned_desk_id, assigned_desk_name)` | Conteos de la bienvenida por rol (S-34, S-54). `scope`: `ALL` / `SUPERVISOR` / `ADVISOR` / `NONE`. Sin filas si el usuario no existe | `SqlWelcomeQueries` (`IWelcomeQueries`) |
| `04_fn_dashboard_user_indicators.sql` | `fn_dashboard_user_indicators(p_now timestamp) -> (role_name, total, active, inactive, pending, rejected, blocked, locked_out, with_session, without_session)` | Usuarios por rol (una fila por Admin/Supervisor/Asesor). Lockout = `LockoutEndDateUtc > p_now`; sesión activa según S-52 | `SqlDashboardQueries.GetUserIndicatorsAsync` |
| `05_fn_dashboard_desk_indicators.sql` | `fn_dashboard_desk_indicators(p_from date, p_to date) -> (desk_id, desk_name, is_active, assigned_advisors, has_open_session, tickets_issued, tickets_attended, tickets_in_progress, tickets_annulled, tickets_pending, avg_wait_minutes, avg_attention_minutes)` | Por punto no borrado; estado del turno derivado (modelo-dominio §8.2); promedios en minutos con 2 decimales | `SqlDashboardQueries.GetDeskIndicatorsAsync` |
| `06_fn_dashboard_staff_indicators.sql` | `fn_dashboard_staff_indicators(p_from date, p_to date) -> (user_id, user_name, full_name, role_name, status_id, desk_id, desk_name, has_active_session, tickets_issued, users_created, users_pending, attentions_completed, attentions_annulled, avg_attention_minutes)` | Por Supervisor (turnos emitidos, usuarios creados y pendientes) y Asesor (atenciones FIN/ANU, promedio); lo que no aplica al rol sale en 0/NULL | `SqlDashboardQueries.GetStaffIndicatorsAsync` |
| `07_sp_close_stale_desk_sessions.sql` | `PROCEDURE sp_close_stale_desk_sessions(p_max_idle_minutes integer)` | Cierra `DeskSessions` abiertas sin heartbeat hace más de N minutos (`EndTime` = ahora UTC, `EndReason = 'ABN'`), S-26 | `SqlDeskSessionMaintenance` (`IDeskSessionMaintenance`), worker periódico |

Notas:

- Instantes en UTC (`timestamp without time zone`); fechas de negocio como `date`. Donde hace falta pasar un instante a fecha de negocio (03, 06) se usa `AT TIME ZONE 'America/Guayaquil'` fijo en el SQL.
- Ids de estado de atención: 1 PEN, 2 ATE, 3 FIN, 4 ANU. Roles por `Roles."Name"` (`Admin`, `Supervisor`, `Asesor`) del tenant.
- En las pruebas unitarias (InMemory) los puertos se reemplazan por `backend/test/StarterKit.Project.Tests/Fakes/Fake*.cs` en `ProjectTestModule`.

## Ejemplos

```sql
SELECT * FROM fn_ticket_next_code(p_attention_type_id => 'INS', p_business_date => DATE '2026-12-04');  -- INS0001
SELECT * FROM fn_menu_by_user(p_user_id => 2);
SELECT * FROM fn_welcome_summary(p_user_id => 2, p_business_date => DATE '2026-12-04');
SELECT * FROM fn_dashboard_user_indicators(p_now => (now() AT TIME ZONE 'UTC')::timestamp);
SELECT * FROM fn_dashboard_desk_indicators(p_from => DATE '2026-12-01', p_to => DATE '2026-12-04');
SELECT * FROM fn_dashboard_staff_indicators(p_from => DATE '2026-12-01', p_to => DATE '2026-12-04');
CALL sp_close_stale_desk_sessions(p_max_idle_minutes => 15);
```

`fn_ticket_next_code` escribe: pruébalo dentro de `BEGIN; … ROLLBACK;`.

## Verificación manual

```sql
\df fn_*
\df sp_*
SELECT * FROM fn_health_check();
```
