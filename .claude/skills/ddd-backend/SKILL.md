---
name: ddd-backend
description: Patrones DDD sobre ASP.NET Boilerplate para el backend de Viamatica — agregados, entidades con comportamiento, value objects, domain services (managers), puertos, AppServices delgados y SOLID. Úsalo siempre que crees o modifiques entidades, reglas de negocio, managers, value objects o AppServices en backend/src, o cuando dudes dónde poner una validación.
---

# DDD sobre ABP

## Capas y dependencias

```
Web.Host ─▶ Web.Core ─▶ Application ─▶ Core (Dominio)  ◀─ EntityFrameworkCore (infraestructura)
```
- **Core** no conoce EF, Npgsql ni HTTP. Define entidades, VO, managers y **puertos** (interfaces) en `Core/App/Shared` o en el módulo.
- **EntityFrameworkCore** implementa los puertos (repositorios, `StoredProcedureExecutor`, `Sql*Queries`, cifrado).
- **Application** orquesta casos de uso; no contiene reglas.

## Entidad / agregado

```csharp
public class Member : FullAuditedEntity<long>
{
    public const int MinAge = 16;
    public string FirstName { get; private set; }
    public Identification Identification { get; private set; }   // VO
    public MobilePhone Phone { get; private set; }
    public EmergencyContact EmergencyContact { get; private set; } // owned
    public DateOnly BirthDate { get; private set; }

    protected Member() { } // EF

    public static Member Register(string firstName, …, DateOnly birthDate, DateOnly today)
    {
        Check.NotNullOrWhiteSpace(firstName, nameof(firstName));
        if (birthDate.AddYears(MinAge) > today) throw new MemberTooYoungException(MinAge);
        if (emergency.Phone == phone) throw new EmergencyPhoneEqualsPhoneException();
        return new Member { … };
    }

    public void ChangeContact(MobilePhone phone, EmergencyContact emergency) { … }
}
```
- Setters privados; construcción por **factory**; mutación por **métodos con nombre de negocio** (`Approve`, `ChangePlan`, `Cancel`).
- `FullAuditedEntity` = borrado lógico + auditoría (creador/fecha/modificador/eliminador).
- Catálogos con código: `FullAuditedEntity<string>` (Id = `"ACT"`, `"INS"`).
- Hijos del agregado (`UserDesk`, `Benefit`) se modifican sólo a través de la raíz (`FrontDesk.AssignAdvisor`, `Plan.AddBenefit`).
- Concurrencia optimista donde hay invariantes de cardinalidad (`FrontDesk` con `xmin`).

## Value objects

- Inmutables, igualdad por valor, validan en el constructor/factory (`Identification.Create("0912345678")` → regex `^\d{10,13}$`).
- Persistencia: `ValueConverter` (VO simple) u `OwnsOne` (VO compuesto) en la configuración EF — **nunca** atributos en Core.

## Domain services (`*Manager : DomainService`)

Usar cuando la regla necesita repositorios, otro agregado, el reloj o un puerto:
- `UserAdministrationManager` (estado inicial según permiso del creador, duplicados incluyendo borrados).
- `FrontDeskManager.AssignAdvisorAsync` (máx. 2 asesores ACT).
- `DeskSessionManager.OpenAsync/EnsureActiveAsync`.
- `TicketManager.IssueAsync` (usa `ITicketCodeGenerator` → `fn_ticket_next_code`).
- `MembershipManager` (`ChangePlan`, `Cancel`, `ChangePaymentMethod` con historial).

## Errores

- Regla violada → `UserFriendlyException(L("Clave"))` (o excepción de dominio que herede de ella). Mensaje en es-EC vía localización.
- Autorización → `AbpAuthorizationException(L("…"))`.
- Nunca devolver `bool`/códigos de error desde el dominio para reglas.

## Tiempo

`IBusinessClock` (`Now`, `Today` en America/Guayaquil). Prohibido `DateTime.Now` y `DateTime.Today` en reglas.

## AppService delgado

```csharp
[AbpAuthorize(PermissionNames.Pages_Members_Members)]
public class MemberAppService : ProjectAppServiceBase, IMemberAppService
{
    [AbpAuthorize(PermissionNames.Pages_Members_Members_Create)]
    public async Task<MemberDto> CreateOrEdit(CreateOrEditMemberDto input)
    {
        var member = input.Id.HasValue
            ? await _memberManager.UpdateAsync(input.Id.Value, …)
            : await _memberManager.RegisterAsync(…);
        return ObjectMapper.Map<MemberDto>(member);
    }
}
```
Obtener → delegar al dominio → mapear. Sin reglas, sin SQL, sin `if` de negocio.

## SOLID aplicado

- **S**: un manager por agregado; un AppService por recurso; consultas pesadas en `I*Queries`.
- **O**: catálogos extienden `CatalogAppServiceBase` en vez de copiar CRUD.
- **L**: fakes de puertos intercambiables en tests.
- **I**: puertos pequeños (`ITicketCodeGenerator` ≠ `IDashboardQueries`).
- **D**: Core depende de interfaces; EF las implementa; registro por convención ABP (`ITransientDependency`).

## Antipatrones (rechazados en review)

- Entidades anémicas con setters públicos y reglas en el AppService.
- `ObjectMapper.Map<Entity>(dto)` para crear/editar entidades.
- Queries LINQ con lógica de negocio en controllers.
- `DateTime.Now`, strings mágicos de estado (usar constantes `UserStatusIds.Active`).
- Atributos `[Table]`, `[Column]`, `[MaxLength]` en entidades de Core (va en `IEntityTypeConfiguration`).
