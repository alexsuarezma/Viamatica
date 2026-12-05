---
name: stored-procedures
description: Cómo crear, desplegar, consumir y probar funciones/stored procedures de PostgreSQL en el backend de Viamatica (estructura adaptada del StoredProcedureRepository de san32-invoicing). Úsalo siempre que vayas a escribir SQL en backend/db/StoreProcedure, agregar una constante a StoredProcedureNames, usar IStoredProcedureExecutor, crear un puerto Sql*Queries o un reporte/indicador que se resuelva en la base.
---

# Funciones y stored procedures (PostgreSQL)

## Piezas

| Pieza | Ubicación |
|---|---|
| Script | `backend/db/StoreProcedure/NN_fn_{nombre}.sql` (o `NN_sp_…` si es `PROCEDURE`) |
| Catálogo de scripts | `backend/db/StoreProcedure/README.md` |
| Constante | `Core/App/Shared/Data/StoredProcedureNames.cs` |
| Ejecutor (puerto) | `Core/App/Shared/Data/IStoredProcedureExecutor.cs` + `DbParam` |
| Ejecutor (impl.) | `EntityFrameworkCore/EntityFrameworkCore/Repositories/StoredProcedureExecutor.cs` |
| Puerto de dominio | p. ej. `ITicketCodeGenerator`, `IDashboardQueries` en Core |
| Implementación del puerto | `EntityFrameworkCore/…/Queries/Sql{Puerto}.cs` (usa el ejecutor) |
| Despliegue | `EntityFrameworkCore/Seed/StoredProcedures/StoredProcedureCreator.cs` |
| Fake para tests unitarios | `backend/test/StarterKit.Project.Tests/Fakes/Fake{Puerto}.cs` |
| Test real | `backend/test/StarterKit.Project.IntegrationTests/StoredProcedures/*` |

## Plantilla de función

```sql
-- 05_fn_dashboard_desk_indicators.sql
-- Indicadores por punto de atención entre dos fechas (inclusive).
CREATE OR REPLACE FUNCTION fn_dashboard_desk_indicators(
    p_from date,
    p_to   date
)
RETURNS TABLE (
    desk_id        integer,
    desk_name      varchar,
    tickets_issued bigint,
    tickets_done   bigint
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT d."Id", d."Name"::varchar,
           COUNT(t."Id"),
           COUNT(t."Id") FILTER (WHERE a."StatusId" = 3)
      FROM "FrontDesks" d
      LEFT JOIN "Tickets" t ON t."DeskId" = d."Id"
                           AND t."BusinessDate" BETWEEN p_from AND p_to
                           AND NOT t."IsDeleted"
      LEFT JOIN "Attentions" a ON a."TicketId" = t."Id"
     WHERE NOT d."IsDeleted"
     GROUP BY d."Id", d."Name";
END;
$$;
```

Reglas:
- `CREATE OR REPLACE` (idempotente). Si cambia la firma de retorno: `DROP FUNCTION IF EXISTS … ;` antes.
- Parámetros `p_snake_case`; columnas de salida `snake_case` (el mapper las convierte a `PascalCase`).
- Tablas/columnas EF entre comillas dobles (`"Tickets"."BusinessDate"`), filtrar `NOT "IsDeleted"`.
- `STABLE` para lecturas; `VOLATILE` (por defecto) si escribe.
- Sólo parámetros: **nunca** SQL dinámico concatenado con entradas.
- Errores de negocio: `RAISE EXCEPTION 'TICKET_SEQUENCE_EXHAUSTED' USING ERRCODE = 'P0001';` y el puerto lo traduce a `UserFriendlyException`.

## Consumo

```csharp
public class SqlTicketCodeGenerator : ITicketCodeGenerator, ITransientDependency
{
    private readonly IStoredProcedureExecutor _sp;
    public SqlTicketCodeGenerator(IStoredProcedureExecutor sp) => _sp = sp;

    public Task<string> NextAsync(string attentionTypeId, DateOnly businessDate) =>
        _sp.ScalarAsync<string>(StoredProcedureNames.TicketNextCode,
            new DbParam("p_attention_type_id", attentionTypeId),
            new DbParam("p_business_date", businessDate));
}
```

El ejecutor:
- construye `SELECT * FROM fn_x(p_a => @p_a, …)` (funciones) o `CALL sp_x(…)` (procedures, `ExecuteProcedureAsync`);
- **nunca** usa `CommandType.StoredProcedure` (Npgsql 7+ lo traduce a `CALL` y falla con funciones);
- se une a la conexión y transacción de la UoW actual (`IDbContextProvider` + `Database.CurrentTransaction`), así `fn_ticket_next_code` y el `INSERT` del ticket son atómicos;
- mapea columnas sin distinguir mayúsculas ni `_` y convierte tipos (`DateOnly`, `decimal`, enums);
- timeout desde `App:CommandTimeout`.

## Despliegue

- Los `.sql` se incluyen como `EmbeddedResource` en el csproj de EF (`<EmbeddedResource Include="..\..\db\StoreProcedure\*.sql" LinkBase="Db\StoreProcedure" />`).
- `StoredProcedureCreator` (llamado desde `SeedHelper`) los ejecuta **en orden por nombre** con `NpgsqlCommand` crudo (no `ExecuteSqlRaw`: las llaves `{}` de plpgsql rompen el formateo) y sólo si el proveedor es Npgsql (los tests InMemory lo saltan).
- Se ejecuta en el Migrator, al arrancar Web.Host y en Docker.

## Checklist de una función nueva

- [ ] `NN_fn_nombre.sql` con comentario de propósito, idempotente
- [ ] Constante en `StoredProcedureNames`
- [ ] Puerto en Core + implementación `Sql*` + fake en tests
- [ ] Fila en `backend/db/StoreProcedure/README.md` (firma, propósito, consumidor, ejemplo)
- [ ] Test de integración (Testcontainers) con datos sembrados
- [ ] `psql`: `\df fn_*` la lista y `SELECT * FROM fn_…(…)` devuelve lo esperado
