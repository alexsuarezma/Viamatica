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

(Las funciones 01 a 07 del plan se agregan en F2-05.)

## Verificación manual

```sql
\df fn_*
SELECT * FROM fn_health_check();
```
