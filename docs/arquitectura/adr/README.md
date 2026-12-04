# Architecture Decision Records (ADR)

Cada ADR tiene: **Estado, Contexto, Decisión, Consecuencias, Alternativas consideradas**. Un ADR aceptado no se edita para cambiar la decisión: se escribe uno nuevo que lo reemplaza (`Estado: Reemplazado por ADR-00N`).

| ADR | Título | Estado | Requisitos |
|---|---|---|---|
| [ADR-001](ADR-001-ddd-sobre-abp.md) | DDD sobre ABP (agregados, managers, AppServices delgados) | Aceptado | REQ-N01, N02, N04 |
| [ADR-002](ADR-002-proteccion-datos-sensibles.md) | Contraseña con hash PBKDF2; correo e identificación con AES-256 determinístico | Aceptado (la parte del socio, pendiente de P-02) | REQ-B07, R08, R12 |
| [ADR-003](ADR-003-jwt-claims-cifrados-jwe.md) | JWT con claims cifrados (JWE A256KW + A256CBC-HS512) y sesiones revocables | Aceptado | REQ-N05, B25 |
| [ADR-004](ADR-004-funciones-postgresql-executor.md) | Funciones PostgreSQL vía `IStoredProcedureExecutor` (SELECT, nunca `CommandType.StoredProcedure`), despliegue embebido | Aceptado | REQ-N06, E08 |
| [ADR-005](ADR-005-codigo-de-turno.md) | Código de turno con `TicketSequences` + `INSERT … ON CONFLICT … RETURNING` en la UoW | Aceptado | REQ-B16, B17, B18 |
| [ADR-006](ADR-006-exclusividad-punto-atencion.md) | Exclusividad del punto: índices únicos parciales en `DeskSession` + `xmin` en `FrontDesk` | Aceptado | REQ-R03, R04, B29 |
| [ADR-007](ADR-007-frontend-zoneless-design-system-menu-bd.md) | Frontend Angular 18 zoneless + design system `vm-*` + menú desde la BD | Aceptado | REQ-C01 a C07, UI19, UI20 |

Plantilla para un ADR nuevo:

```markdown
# ADR-00N — Título
- **Estado:** Propuesto | Aceptado | Reemplazado por ADR-00M
- **Requisitos:** REQ-…
## Contexto
## Decisión
## Consecuencias
## Alternativas consideradas
```
