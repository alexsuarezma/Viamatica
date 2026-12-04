# ADR-001 — DDD sobre ASP.NET Boilerplate

- **Estado:** Aceptado (plan aprobado, 2026-12-04)
- **Requisitos:** REQ-N01, REQ-N02, REQ-N04

## Contexto

El enunciado pide usar "patrón de diseño orientado a dominios (DDD) u orientado a capas (Onion Architecture)", con eliminaciones lógicas y Entity Framework o Dapper.

El repositorio parte de la plantilla de ASP.NET Boilerplate (ABP 9.4.1). Esa plantilla ya separa capas: Core, Application, EntityFrameworkCore, Web.Core y Web.Host. Pero empuja hacia entidades anémicas y CRUD genérico (`AsyncCrudAppService` + `ObjectMapper.Map<Entity>(dto)`).

Las reglas del gimnasio son invariantes que tienen que cumplirse siempre, venga la operación de la UI, de una importación masiva o de Postman. Por ejemplo: máximo 2 asesores por punto, exclusividad del punto, código de turno diario, cambio de plan que reemplaza y conserva la fecha de fin, y edad mínima del socio.

## Decisión

Aplicar **DDD táctico sobre las capas de ABP**:

1. **Agregados** como `FullAuditedEntity<TKey>`. Esto da borrado lógico y auditoría.
   - Setters privados, constructor protegido para EF y **factory estática** que valida.
   - Mutación sólo con **métodos de negocio**: `Approve`, `AssignAdvisor`, `Issue`, `ChangePlan`, `Cancel`…
   - Raíces: `User` (ABP), `FrontDesk`, `DeskSession`, `Ticket`, `Member`, `Plan`, `Membership`, `Payment`, `Menu`, catálogos.
   - Hijos (`UserDesk`, `Attention`, `Benefit`, `MembershipPaymentMethodChange`): sólo a través de la raíz.
2. **Value objects** inmutables (`Identification`, `MobilePhone`, `EmergencyContact`, `TicketCode`) que validan al construirse. Se persisten con `ValueConverter`/`OwnsOne` en la configuración EF, nunca con atributos en Core.
3. **Domain services** (`*Manager : DomainService`) para las reglas que necesitan repositorios, otro agregado, el reloj o un puerto: `UserAdministrationManager`, `FrontDeskManager`, `DeskSessionManager`, `TicketManager`, `AttentionManager`, `MemberManager`, `MembershipManager`, `PaymentManager`, `PlanManager`.
4. **AppServices delgados** (`ProjectAppServiceBase`): obtienen, delegan al dominio y mapean entidad → DTO. Sin `if` de negocio.
5. **Puertos** en Core (`IBusinessClock`, `IFieldEncryptor`, `IStoredProcedureExecutor`, `ITicketCodeGenerator`, `I*Queries`) implementados en EntityFrameworkCore. Core no referencia EF, Npgsql ni ASP.NET.
6. **Errores de negocio** con `UserFriendlyException(L("Clave"))`, localizados en `es-EC`.
7. **Respaldo en BD** de los invariantes críticos (únicos, únicos parciales, checks, `xmin`). El dominio es la primera barrera y la BD la última.

## Consecuencias

- **+** Las reglas viven en un solo lugar y se prueban con unitarias de dominio sin BD; los puertos se reemplazan por fakes.
- **+** La importación masiva reutiliza los mismos managers, sin duplicar validaciones.
- **+** Se cumple la "Nota" del enunciado y queda claro para el evaluador dónde está cada regla (`modelo-dominio.md` §9).
- **−** Más clases que el CRUD genérico de ABP. Se mitiga con `CatalogAppServiceBase` para los catálogos.
- **−** `User` hereda de `AbpUser` con setters públicos. Sus reglas se concentran en `UserAdministrationManager` y en métodos agregados a `User`. Se acepta como excepción documentada.
- **−** Hay que vigilar en la revisión que nadie use `ObjectMapper.Map<Entity>` ni ponga reglas en los AppServices (antipatrones del skill `ddd-backend`).

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| CRUD de ABP (`AsyncCrudAppService`) con validaciones en el AppService | Entidades anémicas, reglas dispersas, difícil de probar. No demuestra DDD. |
| Onion Architecture "pura" con proyectos nuevos (Domain/Application/Infrastructure) | Duplica lo que ABP ya da (UoW, repositorios, auditoría, permisos) y rompe la plantilla. Más costo sin más valor. |
| Dapper en lugar de EF Core | Se pierden migraciones, filtros globales de borrado lógico y auditoría de ABP. Dapper sólo aportaría en reportes, y esos se cubren con funciones SQL (ADR-004). |
