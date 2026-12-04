# Modelo de dominio

> Versión 1.0 — F0-04 (solution-architect) · 2026-12-04
> Fuentes: enunciado (esquema y reglas), `AI/PLAN-DESARROLLO.md` §2, [`supuestos.md`](../requisitos/supuestos.md), ADR-001, ADR-005 y ADR-006.
> Ejecutan este documento: **F2-01** (entidades/VO), **F2-02** (managers), **F2-03** (configuración EF), **F2-04** (semillas) y **F2-05** (SQL).

## 1. Convenciones

- **Ubicación.** Código en inglés, en `backend/src/StarterKit.Project.Core/App/{Modulo}/{Recurso}/`. Módulos: `Security`, `Attention`, `Members`, `Memberships` (+ `Shared`). Las clases de la plantilla ABP (`User`, `Role`) siguen en `Core/Authorization/`.
- **Entidades de negocio.** Heredan `FullAuditedEntity<TKey>`: borrado lógico más `CreationTime/CreatorUserId`, `LastModificationTime/LastModifierUserId`, `DeletionTime/DeleterUserId`.
  - Setters privados, constructor protegido para EF, **factory estática** y **métodos de negocio**.
  - Hijos del agregado (`UserDesk`, `Benefit`, `Attention`, `MembershipPaymentMethodChange`) sólo se modifican a través de la raíz.
- **Entidades técnicas o de historial** (`UserSession`, `DeskSession`, `MembershipPaymentMethodChange`): `CreationAuditedEntity<int>`. Nunca se borran, sólo se cierran.
- **Claves** (S-04):
  - `int` para las entidades nuevas.
  - `bigint` (`long`) para `User` y toda FK a usuarios.
  - `varchar(3)` como PK de los catálogos con código de texto.
- **Persistencia.**
  - Tablas físicas en plural, PascalCase y sin prefijo `Abp` (`modelBuilder.ChangeAbpTablePrefix("")`); columnas en PascalCase.
  - Configuración sólo en `EntityFrameworkCore/Configurations/{Modulo}/*Configuration.cs`, nunca con atributos en Core.
- **Columnas cifradas** (ADR-002): `varchar(1100)` con prefijo `enc:v1:`; sólo admiten igualdad.
- **Tiempo** (S-03): instantes `*Time` en UTC (`timestamp`); fechas de negocio `*Date` como `date`, calculadas con `IBusinessClock` (America/Guayaquil).

## 2. Diagrama de entidades

```mermaid
erDiagram
    Roles ||--o{ UserRoles : "RoleId"
    Users ||--|| UserRoles : "1 rol por usuario"
    UserStatuses ||--o{ Users : "StatusId"
    Users ||--o| UserDesks : "UserId (1 punto por asesor)"
    FrontDesks ||--o{ UserDesks : "DeskId (max 2 asesores ACT)"
    FrontDesks ||--o{ Tickets : "DeskId"
    AttentionTypes ||--o{ Tickets : "AttentionTypeId"
    Users ||--o{ Tickets : "SupervisorUserId"
    Tickets ||--|{ Attentions : "TicketId"
    Members ||--o{ Attentions : "MemberId"
    AttentionTypes ||--o{ Attentions : "AttentionTypeId"
    AttentionStatuses ||--o{ Attentions : "StatusId"
    Users ||--o{ Attentions : "AdvisorUserId"
    Members ||--o{ Payments : "MemberId"
    Memberships ||--o{ Payments : "MembershipId"
    PaymentMethods ||--o{ Payments : "PaymentMethodId"
    Members ||--o{ Memberships : "MemberId"
    Plans ||--o{ Memberships : "PlanId"
    MembershipStatuses ||--o{ Memberships : "StatusId"
    PaymentMethods ||--o{ Memberships : "PaymentMethodId"
    Memberships |o--o| Memberships : "PreviousMembershipId"
    Plans ||--o{ Benefits : "PlanId"
    Memberships ||--o{ MembershipPaymentMethodChanges : "MembershipId"
    Users ||--o{ UserSessions : "UserId"
    FrontDesks ||--o{ DeskSessions : "DeskId"
    Users ||--o{ DeskSessions : "UserId"
    AttentionTypes ||--o{ TicketSequences : "AttentionTypeId"
    Menus |o--o{ Menus : "ParentId"
    Menus ||--o{ RoleMenus : "MenuId"
    Roles ||--o{ RoleMenus : "RoleId"

    Roles {
        int Id PK
        varchar(32) Name UK "Admin, Supervisor, Asesor"
        varchar(64) DisplayName
        bool IsStatic
    }
    UserRoles {
        bigint Id PK
        bigint UserId FK
        int RoleId FK
    }
    UserStatuses {
        varchar(3) Id PK "ACT PEN REC INA BLO"
        varchar(50) Description
        bool IsSystem
    }
    Users {
        bigint Id PK
        varchar(256) UserName UK "10-24, regla del enunciado"
        varchar(64) Name
        varchar(64) Surname
        varchar(1100) EmailAddress UK "cifrado enc:v1"
        varchar(1100) NormalizedEmailAddress "cifrado"
        varchar(128) Password "hash PBKDF2"
        varchar(1100) Identification UK "cifrado"
        varchar(3) StatusId FK
        bool IsActive "derivado de StatusId"
        bigint CreatorUserId "usercreate"
        timestamp CreationTime "creationdate"
        bigint ApproverUserId FK "userapproval"
        timestamp ApprovalTime "dateapproval"
        varchar(250) RejectionReason
        varchar(328) PasswordResetCode
        timestamp PasswordResetCodeExpireTime
        timestamp LockoutEndDateUtc
        int AccessFailedCount
    }
    FrontDesks {
        int Id PK
        varchar(50) Name UK "description"
        bool IsActive "active"
        xid xmin "token de concurrencia"
        timestamp LastAssignmentTime "toca la raiz"
    }
    UserDesks {
        int Id PK
        int DeskId FK
        bigint UserId FK "UK parcial: 1 punto por asesor"
    }
    Tickets {
        int Id PK
        varchar(7) Code "AAA9999, UK con BusinessDate"
        date BusinessDate
        timestamp IssuedTime
        varchar(3) AttentionTypeId FK
        int DeskId FK
        bigint SupervisorUserId FK
    }
    TicketSequences {
        varchar(3) AttentionTypeId PK
        date BusinessDate PK
        int LastNumber "1..9999"
    }
    AttentionTypes {
        varchar(3) Id PK "INS PAG CPL CFP CAN"
        varchar(100) Description
        bool IsSystem
    }
    AttentionStatuses {
        int Id PK "1 2 3 4"
        varchar(3) Code UK "PEN ATE FIN ANU"
        varchar(30) Description
        bool IsSystem
    }
    Attentions {
        int Id PK
        int TicketId FK
        int MemberId FK "nullable"
        varchar(3) AttentionTypeId FK
        int StatusId FK
        bigint AdvisorUserId FK "nullable"
        timestamp StartTime
        timestamp EndTime
        varchar(250) AnnulmentReason
    }
    Members {
        int Id PK
        varchar(50) FirstName
        varchar(50) LastName
        varchar(1100) Identification UK "cifrado, unico incl. borrados"
        date BirthDate
        varchar(1100) Email "cifrado"
        varchar(10) Phone "09 + 8 digitos"
        varchar(120) Address "15-120"
        varchar(100) EmergencyContactName
        varchar(10) EmergencyContactPhone
        date RegistrationDate
        bool IsActive
    }
    Payments {
        int Id PK
        timestamp PaymentDate
        decimal Amount "numeric 10,2 mayor que 0"
        int MemberId FK
        int MembershipId FK
        int PaymentMethodId FK
    }
    MembershipStatuses {
        varchar(3) Id PK "ACT CPL REE CAN VEN"
        varchar(50) Description
        bool IsSystem
    }
    PaymentMethods {
        int Id PK
        varchar(50) Description
        bool IsActive
        bool IsSystem
    }
    Memberships {
        int Id PK
        date StartDate
        date EndDate
        int PlanId FK
        varchar(3) StatusId FK
        int MemberId FK "UK parcial: 1 vigente"
        int PaymentMethodId FK
        int PreviousMembershipId FK
        date CancellationDate
        varchar(250) CancellationReason
    }
    Plans {
        int Id PK
        varchar(100) Name UK
        varchar(150) Description
        int DurationMonths "1-36"
        decimal Price "numeric 10,2 mayor que 0"
        bool IsActive
    }
    Benefits {
        int Id PK
        varchar(50) Name
        int PlanId FK
    }
    MembershipPaymentMethodChanges {
        int Id PK
        int MembershipId FK
        int PreviousPaymentMethodId FK
        int NewPaymentMethodId FK
        bigint ChangedByUserId FK
        timestamp ChangeTime
    }
    UserSessions {
        uuid Id PK
        bigint UserId FK
        varchar(64) Jti UK "jti"
        timestamp LoginTime
        timestamp ExpirationTime
        timestamp LogoutTime
        timestamp RevokedTime
        bigint RevokedByUserId
        varchar(64) ClientIp
        varchar(256) UserAgent
    }
    DeskSessions {
        int Id PK
        int DeskId FK "UK parcial EndTime IS NULL"
        bigint UserId FK "UK parcial EndTime IS NULL"
        timestamp StartTime
        timestamp LastHeartbeatTime
        timestamp EndTime
        varchar(3) EndReason "CLO LOG ABN FRC"
    }
    Menus {
        int Id PK
        varchar(100) Name "clave de localizacion"
        varchar(200) Route
        varchar(50) Icon "ki-outline"
        varchar(128) PermissionName
        int ParentId FK
        int Order
        bool IsActive
    }
    RoleMenus {
        int Id PK
        int RoleId FK
        int MenuId FK "UK RoleId+MenuId"
    }
```

> Se omiten las columnas de auditoría de `FullAuditedEntity` (`IsDeleted`, `Deleter*`, `LastModifier*`) y las columnas internas de ABP de `Users` (`SecurityStamp`, `ConcurrencyStamp`, `TenantId`…).

## 3. Mapeo tabla del enunciado → código

### 3.1 Resumen

| Tabla del enunciado | Clase (Core) | Ruta | Tabla física | PK | Notas |
|---|---|---|---|---|---|
| `rol` | `Role` (ABP `AbpRole<User>`) | `Core/Authorization/Roles/` | `Roles` + `UserRoles` | `int` | Roles estáticos `Admin`, `Supervisor`, `Asesor` (`StaticRoleNames`/`AppRoleConfig`). La FK `user.rolid` se modela con `UserRoles`, restringida a 1 (S-07). |
| `userstatus` | `UserStatus` | `App/Security/UserStatuses/` | `UserStatuses` | `varchar(3)` | Catálogo de sistema (§7.1). |
| `user` | `User` (ABP `AbpUser<User>`, extendido) | `Core/Authorization/Users/` | `Users` | `bigint` | Campos nuevos: `Identification`, `StatusId`, `ApproverUserId`, `ApprovalTime`, `RejectionReason`, `PasswordResetCodeExpireTime`. |
| `userdesk` | `UserDesk` (hijo de `FrontDesk`) | `App/Attention/FrontDesks/` | `UserDesks` | `int` (surrogada) | La PK compuesta del enunciado se reemplaza por surrogada + índice único parcial. Así se puede reasignar después de un borrado lógico. |
| `frontdesk` | `FrontDesk` (raíz) | `App/Attention/FrontDesks/` | `FrontDesks` | `int` | `description` → `Name`, `active CHAR(1)` → `IsActive bool`; `xmin` como token de concurrencia. |
| `ticket` | `Ticket` (raíz) | `App/Attention/Tickets/` | `Tickets` | `int` | `date` → `BusinessDate` + `IssuedTime`; se agrega `AttentionTypeId`. |
| `attentiontype` | `AttentionType` | `App/Attention/AttentionTypes/` | `AttentionTypes` | `varchar(3)` | El código también es el prefijo del turno. |
| `attentionstatus` | `AttentionStatus` | `App/Attention/AttentionStatuses/` | `AttentionStatuses` | `int` | `Code` (`PEN/ATE/FIN/ANU`) para leerlo en el código. |
| `attention` | `Attention` (hijo de `Ticket`) | `App/Attention/Tickets/` | `Attentions` | `int` | Se agregan `AdvisorUserId`, `StartTime`, `EndTime`, `AnnulmentReason`; `MemberId` es nullable hasta identificar al socio. |
| `member` | `Member` (raíz) | `App/Members/Members/` | `Members` | `int` | VOs `Identification`, `MobilePhone`, `EmergencyContact` (owned). Se agregan `RegistrationDate` e `IsActive` (S-35, S-37). |
| `payment` | `Payment` (raíz) | `App/Memberships/Payments/` | `Payments` | `int` | Se agregan `MembershipId` y `PaymentMethodId` (S-47). |
| `membershipstatus` | `MembershipStatus` | `App/Memberships/MembershipStatuses/` | `MembershipStatuses` | `varchar(3)` | Catálogo de sistema (§7.4). |
| `methodpayment` | `PaymentMethod` | `App/Memberships/PaymentMethods/` | `PaymentMethods` | `int` | Se agrega `IsActive`. |
| `membership` | `Membership` (raíz) | `App/Memberships/Memberships/` | `Memberships` | `int` | `startdate/enddate` como `date` (S-05); se agregan `PreviousMembershipId` y `Cancellation*`. |
| `plan` | `Plan` (raíz) | `App/Memberships/Plans/` | `Plans` | `int` | Se agrega `IsActive`. |
| `benefit` | `Benefit` (hijo de `Plan`) | `App/Memberships/Plans/` | `Benefits` | `int` | — |

### 3.2 Columnas

| Tabla.columna del enunciado | Propiedad | Tipo físico | Regla / nota |
|---|---|---|---|
| rol.rolid / rolname | `Role.Id` / `Role.Name` (+ `DisplayName`) | int / varchar(32) | estáticos |
| userstatus.statusid / description | `UserStatus.Id` / `Description` | varchar(3) / varchar(50) | |
| user.userid | `User.Id` | bigint | |
| user.username | `User.UserName` (+ `NormalizedUserName`) | varchar(256) | REQ-B03..B05; único incluidos borrados |
| user.email | `User.EmailAddress` (+ `NormalizedEmailAddress`) | varchar(1100) **cifrado** | único incluidos borrados; búsqueda sólo por igualdad |
| user.password | `User.Password` | varchar(128) **hash** | PBKDF2 (Identity) |
| user.identification | `User.Identification` | varchar(1100) **cifrado** | VO `Identification`; único incluidos borrados (S-13, S-14) |
| user.rolid | `UserRoles(UserId, RoleId)` | — | 1 por usuario |
| user.creationdate / usercreate | `CreationTime` / `CreatorUserId` | timestamp / bigint | auditoría ABP |
| user.userapproval / dateapproval | `ApproverUserId` / `ApprovalTime` | bigint FK / timestamp | se llenan al aprobar |
| user.statusid | `StatusId` | varchar(3) FK | `IsActive = StatusId == ACT` |
| *(nuevo)* | `Name`, `Surname` | varchar(64) | ABP; obligatorios |
| *(nuevo)* | `RejectionReason` | varchar(250) | obligatorio al rechazar |
| *(nuevo)* | `PasswordResetCode` (ABP) / `PasswordResetCodeExpireTime` | varchar(328) / timestamp | 30 min, un solo uso |
| userdesk.userid / deskid | `UserDesk.UserId` / `DeskId` | bigint / int | único parcial `(UserId) WHERE NOT IsDeleted` |
| frontdesk.deskid / description / active | `FrontDesk.Id` / `Name` / `IsActive` | int / varchar(50) / bool | `Name` único entre no borrados |
| ticket.ticketid / code | `Ticket.Id` / `Code` | int / varchar(7) | check `^[A-Z]{3}[0-9]{4}$`; único `(BusinessDate, Code)` |
| ticket.date | `BusinessDate` + `IssuedTime` | date + timestamp | |
| ticket.deskid / usersupervisorid | `DeskId` / `SupervisorUserId` | int FK / bigint FK | |
| *(nuevo)* | `Ticket.AttentionTypeId` | varchar(3) FK | prefijo del código |
| attentiontype.typeid / description | `AttentionType.Id` / `Description` | varchar(3) / varchar(100) | check `^[A-Z]{3}$` |
| attentionstatus.statusid / description | `AttentionStatus.Id` / `Description` (+ `Code`) | int / varchar(30) | |
| attention.attentionid / ticketid / memberid / typeid / statusid | `Attention.Id` / `TicketId` / `MemberId?` / `AttentionTypeId` / `StatusId` | int / int / int? / varchar(3) / int | |
| *(nuevo)* | `AdvisorUserId?`, `StartTime?`, `EndTime?`, `AnnulmentReason?` | bigint / timestamp / timestamp / varchar(250) | |
| member.memberid / name / lastname | `Member.Id` / `FirstName` / `LastName` | int / varchar(50) / varchar(50) | obligatorios |
| member.identification | `Identification` (VO) | varchar(1100) **cifrado** (S-39) | `^\d{10,13}$`; único **sin** filtro de borrado |
| member.birthdate | `BirthDate` | date | edad ≥ 16 a `RegistrationDate` |
| member.email | `Email` | varchar(1100) **cifrado** (S-39) | obligatorio, no único (S-38) |
| member.phonenumber | `Phone` (VO `MobilePhone`) | varchar(10) | `^09\d{8}$` |
| member.address | `Address` | varchar(120) | check `char_length(trim) >= 15` |
| member.emergencycontact / emergencyphone | `EmergencyContact.Name` / `.Phone` (owned) | varchar(100) / varchar(10) | `Phone ≠ Member.Phone` |
| *(nuevo)* | `RegistrationDate`, `IsActive` | date / bool | S-35, S-37 |
| payment.paymentid / paymentdate / amount / memberid | `Payment.Id` / `PaymentDate` / `Amount` / `MemberId` | int / timestamp / numeric(10,2) / int | check `Amount > 0` |
| *(nuevo)* | `MembershipId`, `PaymentMethodId` | int FK | S-47 |
| membershipstatus.statusid / description | `MembershipStatus.Id` / `Description` | varchar(3) / varchar(50) | |
| methodpayment.methodpaymentid / description | `PaymentMethod.Id` / `Description` | int / varchar(50) | |
| membership.membershipid / startdate / enddate | `Membership.Id` / `StartDate` / `EndDate` | int / date / date | check `EndDate >= StartDate` |
| membership.planid / statusid / memberid / methodpaymentid | `PlanId` / `StatusId` / `MemberId` / `PaymentMethodId` | FKs | único parcial `(MemberId) WHERE StatusId IN ('ACT','CPL') AND NOT IsDeleted` |
| *(nuevo)* | `PreviousMembershipId?`, `CancellationDate?`, `CancellationReason?` | int / date / varchar(250) | |
| plan.planid / planname / description / durationmonths / price | `Plan.Id` / `Name` / `Description` / `DurationMonths` / `Price` | int / varchar(100) / varchar(150) / int / numeric(10,2) | checks `DurationMonths BETWEEN 1 AND 36`, `Price > 0` |
| benefit.benefitid / benefitname / planid | `Benefit.Id` / `Name` / `PlanId` | int / varchar(50) / int | |

## 4. Entidades de soporte

| Entidad | Módulo / ruta | Tabla | Propósito | Reglas clave |
|---|---|---|---|---|
| `UserSession` | `App/Security/UserSessions/` | `UserSessions` | Un registro por token emitido (`jti`). Alimenta "sesión activa", el logout real y la revocación (ADR-003). | `TokenId` único. Activa = `LogoutTime IS NULL AND RevokedTime IS NULL AND ExpirationTime > now()` (S-52). |
| `DeskSession` | `App/Attention/DeskSessions/` | `DeskSessions` | Ocupación exclusiva de un punto por un asesor (ADR-006). | Únicos parciales `(DeskId) WHERE EndTime IS NULL` y `(UserId) WHERE EndTime IS NULL`. `EndReason`: `CLO` cierre normal, `LOG` logout, `ABN` abandonada (15 min), `FRC` forzada por Supervisor. |
| `TicketSequence` | `App/Attention/Tickets/` (clase de persistencia, no agregado) | `TicketSequences` | Contador por `(AttentionTypeId, BusinessDate)`. Sólo lo escribe `fn_ticket_next_code` (ADR-005). | PK compuesta; `LastNumber` de 1 a 9999. |
| `MembershipPaymentMethodChange` | `App/Memberships/Memberships/` (hijo de `Membership`) | `MembershipPaymentMethodChanges` | Historial de "quién y cuándo" cambió la forma de pago (REQ-B22). | Sólo inserción. `PreviousPaymentMethodId ≠ NewPaymentMethodId`. |
| `Menu` | `App/Security/Menus/` | `Menus` | Ítems del menú lateral (árbol por `ParentId`). | `Name` = clave de localización; `PermissionName` opcional (doble filtro, REQ-B26 CA4). |
| `RoleMenu` | `App/Security/Menus/` | `RoleMenus` | Qué ítems ve cada rol. | Único `(RoleId, MenuId) WHERE NOT IsDeleted`. |

## 5. Agregados e invariantes

| Agregado (raíz → hijos) | Invariantes | Dónde se aplica | Respaldo en BD |
|---|---|---|---|
| **User** (ABP) | Nombre de usuario y contraseña según `UserValidationRules`. `UserName`, correo e identificación únicos incluidos borrados. Un rol (Supervisor o Asesor). Estado inicial según el creador. Transiciones de estado válidas (§8.1). Sólo `ACT` inicia sesión. | `UserAdministrationManager`, `User.Approve/Reject/ChangeStatus/MarkPendingApproval` | Únicos en `NormalizedUserName`, `NormalizedEmailAddress`, `Identification` (sin filtro). FK `StatusId`. |
| **FrontDesk** → `UserDesk` | Máx. 2 asesores `ACT` asignados (S-23). Un asesor en un solo punto. Sólo se asignan usuarios `ACT` con rol Asesor. No se desasigna con sesión abierta. No se inactiva ni elimina con sesión abierta o turnos pendientes del día. | `FrontDesk.AssignAdvisor/UnassignAdvisor/Deactivate`, `FrontDeskManager` | `xmin` (concurrencia optimista; cada asignación **modifica la raíz**, ver ADR-006). Único parcial `UserDesks(UserId)`. |
| **DeskSession** | Un punto con una sola sesión abierta. Un usuario con una sola sesión abierta. Sólo la abre un asesor asignado al punto. Abandonada tras 15 min sin heartbeat. | `DeskSessionManager.OpenAsync/HeartbeatAsync/CloseAsync/ForceCloseAsync/EnsureActiveAsync` | Únicos parciales `WHERE EndTime IS NULL` (ADR-006). |
| **Ticket** → `Attention` | El código cumple `AAA9999`, lo genera la secuencia diaria por tipo y es único por día. El punto está activo y tiene ≥1 asesor. Se reasigna o anula sólo si está *Pendiente*. Al emitir se crea la atención `PEN` inicial. Atenciones: `PEN → ATE → FIN`, `PEN/ATE → ANU`. Para `FIN` hace falta `MemberId`. Un asesor con una sola atención `ATE`. Para operar, el asesor necesita sesión de punto activa en el punto del turno. | `TicketManager.IssueAsync/ReassignAsync/AnnulAsync`, `AttentionManager.StartAsync/IdentifyMemberAsync/AddProcessAsync/CompleteAsync/AnnulAsync`, `Ticket.*`, `Attention.Start/IdentifyMember/Complete/Annul` | Check del código, único `(BusinessDate, Code)`, `fn_ticket_next_code` (ADR-005). |
| **Member** | Identificación `^\d{10,13}$`, única también entre borrados e inmutable. Edad ≥ 16 a `RegistrationDate`. Dirección de 15 a 120. Teléfonos `^09\d{8}$`. Teléfono de emergencia ≠ teléfono. No se elimina con membresía vigente. | `Member.Register/Update/Activate/Deactivate`, VOs, `MemberManager.RegisterAsync/UpdateAsync/DeleteAsync` | Único `Identification` sin filtro; checks de longitud de `Address` y formato de teléfonos. |
| **Plan** → `Benefit` | Nombre único, duración de 1 a 36, precio > 0. No se elimina con membresías vigentes. Los beneficios se agregan y quitan por la raíz. | `Plan.Create/Update/AddBenefit/RemoveBenefit`, `PlanManager` | Checks; único parcial `Name`. |
| **Membership** → `MembershipPaymentMethodChange` | Una vigente (`ACT`/`CPL`) por socio. Inscripción: socio activo sin vigente y plan activo. `ChangePlan`: la vigente pasa a `REE` y se crea una nueva `CPL` con la misma `EndDate`. `Cancel`: `CAN` y `EndDate` = hoy. `ChangePaymentMethod`: forma distinta y activa, con historial. Vencida si `EndDate < hoy` (S-46). | `Membership.Enroll/ReplaceByPlanChange/StartFromPlanChange/Cancel/ChangePaymentMethod/Expire`, `MembershipManager` | Único parcial de vigentes; check `EndDate >= StartDate`. |
| **Payment** | Monto > 0 con 2 decimales como máximo. Ligado a la membresía vigente del socio. No editable; anular = borrado lógico. | `Payment.Register`, `PaymentManager.RegisterAsync` | Check `Amount > 0`, `numeric(10,2)`. |
| **Catálogos** (`UserStatus`, `AttentionType`, `AttentionStatus`, `MembershipStatus`, `PaymentMethod`) | Registros `IsSystem` no se eliminan ni cambian de código (S-50). `AttentionType.Id` cumple `^[A-Z]{3}$`. | `CatalogEntity.Rename/EnsureDeletable` + `CatalogAppServiceBase` | Check del código de `AttentionTypes`. |
| **Menu** → `RoleMenu` | Árbol sin ciclos (`ParentId` no es descendiente). `SetRoleMenus` reemplaza el conjunto completo. | `MenuManager` | Único `(RoleId, MenuId)`. |

## 6. Value objects

| VO | Valor | Validación | Usado en | Persistencia |
|---|---|---|---|---|
| `Identification` | string | `Trim()`, `^\d{10,13}$` → `InvalidIdentification` | `Member.Identification`, `User.Identification` | `ValueConverter` VO ↔ string **compuesto** con `EncryptedStringConverter` (una sola conversión por propiedad, la arma F1-04/F2-03) |
| `MobilePhone` | string | `^09\d{8}$` → `InvalidMobilePhone` | `Member.Phone`, `EmergencyContact.Phone` | `ValueConverter` → `varchar(10)` |
| `EmergencyContact` | Name + `MobilePhone` | Name obligatorio, de 1 a 100 | `Member.EmergencyContact` | `OwnsOne` → columnas `EmergencyContactName`, `EmergencyContactPhone` |
| `TicketCode` *(propuesto)* | string | Se construye con `TicketCode.From(typeId, number)`: `^[A-Z]{3}$`, `1..9999` → `AAA0001` | `Ticket.Code` | `ValueConverter` → `varchar(7)` |
| `DateRange` *(Application)* | From, To (`DateOnly`) | `From ≤ To`, como máximo 366 días → `DateRangeInvalid` | inputs del Dashboard | — |

## 7. Catálogos y semillas

Las crea `CatalogCreator`, de forma idempotente ("agregar si no existe" por código). Todas llevan `IsSystem = true`.

### 7.1 `UserStatuses`
| Id | Descripción |
|---|---|
| ACT | Activo |
| PEN | Pendiente de aprobación |
| REC | Rechazado |
| INA | Inactivo |
| BLO | Bloqueado |

### 7.2 `AttentionTypes`
| Id | Descripción |
|---|---|
| INS | Inscripción |
| PAG | Pago de membresía |
| CPL | Cambio de plan |
| CFP | Cambio de forma de pago |
| CAN | Cancelación de membresía |

### 7.3 `AttentionStatuses`
| Id | Code | Descripción |
|---|---|---|
| 1 | PEN | Pendiente |
| 2 | ATE | En atención |
| 3 | FIN | Finalizada |
| 4 | ANU | Anulada |

### 7.4 `MembershipStatuses`
| Id | Descripción |
|---|---|
| ACT | Activa |
| CPL | Cambio de plan |
| REE | Reemplazada |
| CAN | Cancelada |
| VEN | Vencida |

### 7.5 `PaymentMethods`
| Id | Descripción |
|---|---|
| 1 | Efectivo |
| 2 | Tarjeta de crédito |
| 3 | Tarjeta de débito |
| 4 | Transferencia |
| 5 | Débito automático |

Las constantes viven en Core: `UserStatusIds`, `AttentionTypeIds`, `AttentionStatusIds`, `MembershipStatusIds`, `PaymentMethodIds`. No se usan strings mágicos.

### 7.6 Menú y `RoleMenus` (`MenuCreator`)

Las rutas y los íconos son sugerencias que confirman el ui-designer y el frontend (F1-09 / F4-01). La clave de localización va en **ambos** XML.

| Orden | Clave (`Name`) | Padre | Ruta sugerida | Ícono (`ki-outline`) | `PermissionName` | Admin | Supervisor | Asesor |
|---|---|---|---|---|---|:-:|:-:|:-:|
| 10 | `Menu.Welcome` | — | `/app/welcome` | `ki-home` | — | ✓ | ✓ | ✓ |
| 20 | `Menu.Dashboard` | — | `/app/dashboard` | `ki-chart-simple` | `Pages.Dashboard` | ✓ | | |
| 30 | `Menu.Security` | — | (grupo) | `ki-shield-tick` | — | ✓ | ✓ | |
| 31 | `Menu.Users` | Security | `/app/security/users` | `ki-profile-user` | `Pages.Security.Users` | ✓ | ✓ | |
| 32 | `Menu.Roles` | Security | `/app/security/roles` | `ki-security-user` | `Pages.Security.Roles` | ✓ | | |
| 33 | `Menu.Menus` | Security | `/app/security/menus` | `ki-burger-menu-2` | `Pages.Security.Menus` | ✓ | | |
| 34 | `Menu.UserSessions` | Security | `/app/security/sessions` | `ki-time` | `Pages.Security.UserSessions` | ✓ | | |
| 40 | `Menu.Attention` | — | (grupo) | `ki-people` | — | ✓ | ✓ | ✓ |
| 41 | `Menu.FrontDesks` | Attention | `/app/attention/front-desks` | `ki-geolocation` | `Pages.Attention.FrontDesks` | ✓ | | |
| 42 | `Menu.DeskAssignments` | Attention | `/app/attention/desk-assignments` | `ki-switch` | `Pages.Attention.DeskAssignments` | | ✓ | |
| 43 | `Menu.Tickets` | Attention | `/app/attention/tickets` | `ki-tablet-text-down` | `Pages.Attention.Tickets` | | ✓ | |
| 44 | `Menu.MemberService` | Attention | `/app/attention/service` | `ki-message-text-2` | `Pages.Attention.Attentions` | | | ✓ |
| 50 | `Menu.Members` | — | `/app/members` | `ki-user-square` | `Pages.Members.Members` | | | ✓ |
| 60 | `Menu.Plans` | — | `/app/memberships/plans` | `ki-award` | `Pages.Memberships.Plans` | ✓ | | |
| 70 | `Menu.Catalogs` | — | (grupo) | `ki-category` | — | ✓ | | |
| 71 | `Menu.UserStatuses` | Catalogs | `/app/catalogs/user-statuses` | `ki-badge` | `Pages.Security.UserStatuses` | ✓ | | |
| 72 | `Menu.AttentionTypes` | Catalogs | `/app/catalogs/attention-types` | `ki-questionnaire-tablet` | `Pages.Attention.AttentionTypes` | ✓ | | |
| 73 | `Menu.AttentionStatuses` | Catalogs | `/app/catalogs/attention-statuses` | `ki-status` | `Pages.Attention.AttentionStatuses` | ✓ | | |
| 74 | `Menu.MembershipStatuses` | Catalogs | `/app/catalogs/membership-statuses` | `ki-medal-star` | `Pages.Memberships.MembershipStatuses` | ✓ | | |
| 75 | `Menu.PaymentMethods` | Catalogs | `/app/catalogs/payment-methods` | `ki-wallet` | `Pages.Memberships.PaymentMethods` | ✓ | | |

Los grupos se asignan a un rol si éste tiene al menos un hijo. `fn_menu_by_user` devuelve los ítems del rol más sus ancestros.

### 7.7 Datos base y demo

| Semilla | Contenido | Condición |
|---|---|---|
| Roles + matriz | `Admin`, `Supervisor`, `Asesor` (estáticos) + `RolePermissionSyncBuilder` con la matriz del contrato de API (§ Matriz) | siempre |
| Administrador | `administrador01`, rol Admin, `ACT`, contraseña desde `App__AdminPassword` | siempre (F0-08) |
| Lockout | `MaxFailedAccessAttemptsBeforeLockout = 5`, `DefaultAccountLockoutSeconds = 900`, `IsLockoutEnabled = true` | siempre |
| Funciones SQL | `StoredProcedureCreator` (01–07) | siempre, sólo Npgsql |
| Demo | `supervisor01`; `asesor0001`, `asesor0002`; 3 puntos ("Punto de atención 1..3", los 2 asesores asignados al 1 y al 2); 3 planes (Mensual 1 mes, Trimestral 3, Anual 12) con 2–4 beneficios; 5 socios con datos válidos | `App:SeedDemoData = true` |

## 8. Máquinas de estado

### 8.1 Usuario (`UserStatus`)

```mermaid
stateDiagram-v2
    [*] --> ACT : alta por Admin
    [*] --> PEN : alta por Supervisor / import Supervisor
    PEN --> ACT : Approve (Admin)
    PEN --> REC : Reject + motivo (Admin)
    ACT --> INA : ChangeStatus (Admin)
    INA --> ACT : ChangeStatus (Admin) [cupo de punto OK]
    ACT --> BLO : ChangeStatus (Admin)
    BLO --> ACT : ChangeStatus / Unlock (Admin) [cupo de punto OK]
    REC --> [*]
```

El lockout temporal de ABP (5 intentos, 900 s) **no** cambia el estado. `Unlock` lo limpia (S-11).

### 8.2 Atención (`AttentionStatus`) y estado derivado del turno

```mermaid
stateDiagram-v2
    [*] --> PEN : Ticket.Issue (atención inicial)
    [*] --> ATE : AddProcess (mismo turno)
    PEN --> ATE : Start (asesor con sesión de punto)
    ATE --> FIN : Complete [MemberId]
    PEN --> ANU : Annul turno (Supervisor) / no se presentó (Asesor)
    ATE --> ANU : Annul + motivo (Asesor)
    FIN --> [*]
    ANU --> [*]
```

Estado del turno (S-29), calculado por prioridad:

| Si sus atenciones… | Estado del turno |
|---|---|
| tienen alguna `ATE` | En atención |
| son todas `PEN` | Pendiente |
| son todas `ANU` | Anulado |
| cualquier otro caso | Finalizado |

### 8.3 Membresía (`MembershipStatus`)

```mermaid
stateDiagram-v2
    [*] --> ACT : Enroll
    [*] --> CPL : ChangePlan (registro nuevo)
    ACT --> REE : ChangePlan (registro anterior)
    CPL --> REE : ChangePlan (registro anterior)
    ACT --> CAN : Cancel (EndDate = hoy)
    CPL --> CAN : Cancel (EndDate = hoy)
    ACT --> VEN : EndDate < hoy
    CPL --> VEN : EndDate < hoy
    REE --> [*]
    CAN --> [*]
    VEN --> [*]
```

## 9. Reglas → dónde se aplican

| Regla (REQ) | Manager / método | Entidad / VO | Respaldo BD | Clave de error |
|---|---|---|---|---|
| Estado inicial según el creador (B01, B02) | `UserAdministrationManager.CreateAsync`: con permiso `Pages.Security.Users.Approve` queda `ACT`, si no `PEN` | `User.MarkPendingApproval()` | — | — |
| Usuario/contraseña (B03, B04, B06) | `UserAdministrationManager` + `UserValidationRules` | — | — | `UserNameRulesMessage`, `PasswordRulesMessage` |
| Duplicados incl. borrados (B05) | `UserAdministrationManager.EnsureUniqueAsync` (`IgnoreQueryFilters`) | — | Únicos sin filtro | `UserNameAlreadyExists`, `EmailAlreadyExists`, `IdentificationAlreadyExists` |
| Rol asignable, un rol (R02) | `UserAdministrationManager.SetRoleAsync` | — | — | `RoleNotAssignable` |
| Aprobar / rechazar (B02) | `UserAdministrationManager.ApproveAsync/RejectAsync` | `User.Approve(approverId, now)`, `User.Reject(reason)` | — | `UserNotPendingApproval` |
| Transiciones de estado (B08) | `UserAdministrationManager.ChangeStatusAsync` (+ revoca sesiones, cierra sesión de punto, re-valida el cupo del punto al reactivar) | `User.ChangeStatus` | FK `StatusId` | `InvalidUserStatusTransition`, `CannotModifyProtectedUser`, `DeskMaxAdvisorsReached` |
| Último administrador activo (B01, S-56) | `UserAdministrationManager.EnsureNotLastAdministratorAsync` (llamado en `DeleteAsync`, `ChangeStatusAsync`, `SetRoleAsync`) | — | — | `LastAdministratorCannotBeRemoved`, `CannotModifyProtectedUser` |
| Login sólo `ACT` (B08) | `LogInManager` (override) | — | — | `UserNotActive` |
| Máx. 2 asesores, 1 punto por asesor (R03) | `FrontDeskManager.AssignAdvisorAsync` | `FrontDesk.AssignAdvisor(user, activeAdvisorCount)` | `xmin`, único parcial `UserDesks(UserId)` | `DeskMaxAdvisorsReached`, `AdvisorAlreadyAssigned`, `UserIsNotActiveAdvisor`, `DeskConcurrentModification` |
| Desasignar sin sesión (S-24) | `FrontDeskManager.UnassignAdvisorAsync` | `FrontDesk.UnassignAdvisor` | — | `AdvisorHasOpenDeskSession` |
| Punto en uso (S-25) | `FrontDeskManager.DeactivateAsync/DeleteAsync` | `FrontDesk.Deactivate` | — | `DeskInUse` |
| Exclusividad del punto (R04) | `DeskSessionManager.OpenAsync` (cierra abandonadas, valida asignación) | `DeskSession.Open/Heartbeat/Close` | Únicos parciales | `DeskOccupied`, `UserHasOpenDeskSession`, `AdvisorNotAssignedToDesk`, `DeskInactive` |
| Sesión activa para atender (S-27) | `DeskSessionManager.EnsureActiveAsync(userId, deskId)` | — | — | `DeskSessionRequired`, `DeskSessionClosed` |
| Emitir turno (R06, B16–B18) | `TicketManager.IssueAsync` → `ITicketCodeGenerator` | `Ticket.Issue(code, …)` + `TicketCode` | `fn_ticket_next_code`, check, único | `DeskInactive`, `DeskHasNoAdvisors`, `TicketSequenceExhausted` |
| Reasignar / anular turno (R06) | `TicketManager.ReassignAsync/AnnulAsync` | `Ticket.Reassign/Annul` | — | `TicketNotPending` |
| Tomar turno / procesos (R07, B28) | `AttentionManager.*` (+ `EnsureActiveAsync`) | `Ticket.StartAttention/AddProcess/…`, `Attention.*` | — | `TicketNotInAdvisorDesk`, `AdvisorHasAttentionInProgress`, `MemberRequiredToComplete`, `AttentionNotInProgress` |
| Validaciones del socio (B10–B14, R13) | `MemberManager.RegisterAsync/UpdateAsync` | `Member.Register/Update`, VOs | Checks, `varchar` | `InvalidIdentification`, `MemberTooYoung`, `AddressLengthInvalid`, `InvalidMobilePhone`, `EmergencyPhoneEqualsPhone` |
| Socio único / restauración (R12) | `MemberManager.RegisterAsync` (`IgnoreQueryFilters`, `UnDelete`) | `Member.Restore` | Único sin filtro | `MemberAlreadyRegistered` |
| Borrar socio (B09) | `MemberManager.DeleteAsync` | — | — | `MemberHasCurrentMembership` |
| Inscripción (R10) | `MembershipManager.EnrollAsync` (socio + membresía + pago en la misma UoW) | `Membership.Enroll`, `Payment.Register` | Único parcial de vigentes | `MemberHasCurrentMembership`, `PlanInactive`, `MemberInactive` |
| Cambio de plan (B20) | `MembershipManager.ChangePlanAsync` | `Membership.ReplaceByPlanChange()` + `Membership.StartFromPlanChange(prev, plan, today)` | idem | `SamePlan`, `PlanInactive`, `MembershipNotCurrent`, `MemberInactive` |
| Cancelación (B21) | `MembershipManager.CancelAsync` | `Membership.Cancel(today, reason)` | — | `MembershipNotCurrent` |
| Cambio de forma de pago (B22) | `MembershipManager.ChangePaymentMethodAsync` | `Membership.ChangePaymentMethod(newId, userId, now)` → agrega `MembershipPaymentMethodChange` | — | `SamePaymentMethod`, `MembershipNotCurrent`, `PaymentMethodInactive` |
| Vencimiento (S-46) | `MembershipManager.ExpireIfDueAsync` | `Membership.Expire(today)` | — | — |
| Pago (R11) | `PaymentManager.RegisterAsync` | `Payment.Register` | Check `Amount > 0` | `PaymentAmountInvalid`, `MemberWithoutCurrentMembership` |
| Plan (R14) | `PlanManager.CreateAsync/UpdateAsync/DeleteAsync` | `Plan.*` | Checks, único | `PlanNameAlreadyExists`, `PlanDataInvalid`, `PlanHasCurrentMemberships` |
| Catálogos de sistema (B23) | `CatalogAppServiceBase` → `entity.EnsureDeletable()` | `CatalogEntity` | — | `SystemCatalogItemCannotBeDeleted` |

## 10. Puertos (Core) e implementaciones

| Puerto | Ubicación | Contrato | Implementación (EF) | Fake en tests |
|---|---|---|---|---|
| `IBusinessClock` | `Core/App/Shared/Timing/` | `DateTime UtcNow`, `DateOnly Today` (Guayaquil), `DateTime ToBusinessTime(DateTime utc)` | `BusinessClock` (Core, `TimeZoneInfo` "America/Guayaquil"; configurable con `App:BusinessTimeZone`) | `FakeBusinessClock` |
| `IFieldEncryptor` | `Core/App/Shared/Security/` | `Encrypt`, `Decrypt`, `IsEncrypted` | `DeterministicAesFieldEncryptor` (ADR-002) | clave de prueba |
| `IStoredProcedureExecutor` + `DbParam` + `StoredProcedureNames` | `Core/App/Shared/Data/` | `QueryAsync<T>`, `ScalarAsync<T>`, `QueryTableAsync`, `ExecuteProcedureAsync` | `StoredProcedureExecutor` (ADR-004) | — |
| `ITicketCodeGenerator` | `Core/App/Attention/Tickets/` | `Task<string> NextAsync(string attentionTypeId, DateOnly businessDate)` | `SqlTicketCodeGenerator` → `fn_ticket_next_code` | `FakeTicketCodeGenerator` (contador en memoria) |
| `IMenuQueries` | `Core/App/Security/Menus/` | `GetByUserAsync(long userId)` | `SqlMenuQueries` → `fn_menu_by_user` | `FakeMenuQueries` |
| `IWelcomeQueries` | `Core/App/Security/Welcome/` | `GetSummaryAsync(long userId, DateOnly businessDate)` | `SqlWelcomeQueries` → `fn_welcome_summary` | `FakeWelcomeQueries` |
| `IDashboardQueries` | `Core/App/Dashboard/` | `GetUserIndicatorsAsync(DateTime utcNow)`, `GetDeskIndicatorsAsync(DateOnly from, DateOnly to)`, `GetStaffIndicatorsAsync(DateOnly from, DateOnly to)` | `SqlDashboardQueries` → `fn_dashboard_*` | `FakeDashboardQueries` |

El cierre periódico de sesiones abandonadas lo hace un `PeriodicBackgroundWorker` (Application o Web.Core). Usa `IStoredProcedureExecutor.ExecuteProcedureAsync(StoredProcedureNames.CloseStaleDeskSessions, p_max_idle_minutes)`, que hace `CALL sp_close_stale_desk_sessions`.

### Funciones SQL (`backend/db/StoreProcedure/`)

| Script | Firma | Consumidor |
|---|---|---|
| `01_fn_ticket_next_code.sql` | `fn_ticket_next_code(p_attention_type_id varchar, p_business_date date) → varchar(7)` | `SqlTicketCodeGenerator` |
| `02_fn_menu_by_user.sql` | `fn_menu_by_user(p_user_id bigint) → TABLE(id, parent_id, name, route, icon, permission_name, "order")` | `SqlMenuQueries` |
| `03_fn_welcome_summary.sql` | `fn_welcome_summary(p_user_id bigint, p_business_date date) → TABLE(attended_tickets_today, pending_approvals, …)` | `SqlWelcomeQueries` |
| `04_fn_dashboard_user_indicators.sql` | `fn_dashboard_user_indicators(p_now timestamp) → TABLE(role_name, total, active, inactive, pending, rejected, blocked, locked_out, with_session, without_session)` | `SqlDashboardQueries` |
| `05_fn_dashboard_desk_indicators.sql` | `fn_dashboard_desk_indicators(p_from date, p_to date) → TABLE(desk_id, desk_name, …)` | `SqlDashboardQueries` |
| `06_fn_dashboard_staff_indicators.sql` | `fn_dashboard_staff_indicators(p_from date, p_to date) → TABLE(user_id, user_name, role_name, …)` | `SqlDashboardQueries` |
| `07_sp_close_stale_desk_sessions.sql` | `PROCEDURE sp_close_stale_desk_sessions(p_max_idle_minutes int)` | worker periódico |

## 11. Índices y restricciones (resumen para F2-03)

| Tabla | Índice / restricción |
|---|---|
| `Users` | Únicos **sin filtro** de borrado en `(TenantId, NormalizedUserName)`, `(TenantId, NormalizedEmailAddress)` y `(TenantId, Identification)` (amplían los índices de ABP; en el tenant Default equivalen a únicos por columna). FK `StatusId`, `ApproverUserId`. |
| `UserDesks` | Únicos parciales `(UserId) WHERE NOT "IsDeleted"` y `(DeskId, UserId) WHERE NOT "IsDeleted"`. |
| `FrontDesks` | Único parcial `(Name) WHERE NOT "IsDeleted"`. `xmin` como `IsRowVersion()`. |
| `DeskSessions` | Únicos parciales `(DeskId) WHERE "EndTime" IS NULL` y `(UserId) WHERE "EndTime" IS NULL`. Índice `(LastHeartbeatTime) WHERE "EndTime" IS NULL`. |
| `Tickets` | Único `(BusinessDate, Code)`. Check `"Code" ~ '^[A-Z]{3}[0-9]{4}$'`. Índices `(BusinessDate, DeskId)` y `(BusinessDate, SupervisorUserId)`. |
| `TicketSequences` | PK `(AttentionTypeId, BusinessDate)`. Check `"LastNumber" BETWEEN 1 AND 9999`. |
| `AttentionTypes` | Check `"Id" ~ '^[A-Z]{3}$'`. |
| `AttentionStatuses` | Único `Code`. |
| `Attentions` | Índices `(TicketId)`, `(AdvisorUserId, StatusId)` y `(MemberId)`. |
| `Members` | Único `(Identification)` **sin filtro**. Checks `char_length(trim("Address")) BETWEEN 15 AND 120`, `"Phone" ~ '^09[0-9]{8}$'`, `"EmergencyContactPhone" ~ '^09[0-9]{8}$'` y `"Phone" <> "EmergencyContactPhone"`. |
| `Memberships` | Único parcial `(MemberId) WHERE "StatusId" IN ('ACT','CPL') AND NOT "IsDeleted"`. Check `"EndDate" >= "StartDate"`. |
| `Payments` | Check `"Amount" > 0`. Índices `(MemberId)` y `(MembershipId)`. |
| `Plans` | Único parcial `(Name) WHERE NOT "IsDeleted"`. Checks `"DurationMonths" BETWEEN 1 AND 36` y `"Price" > 0`. |
| `UserSessions` | PK `uuid` (`Entity<Guid>`). Único `(Jti)`. Índice `(UserId) WHERE "LogoutTime" IS NULL AND "RevokedTime" IS NULL`. |
| `RoleMenus` | Único parcial `(RoleId, MenuId) WHERE NOT "IsDeleted"`. |

## 12. Claves de localización de errores (propuestas)

Van en el bloque del módulo, **en ambos XML** (`Project.xml` y `Project-es-EC.xml`). Las que ya existen se marcan con *(existe)*.

| Módulo | Claves |
|---|---|
| Security | `UserNameRulesMessage` *(existe)*, `PasswordRulesMessage` *(existe)*, `UserNameAlreadyExists`, `EmailAlreadyExists`, `IdentificationAlreadyExists`, `RoleNotAssignable`, `UserNotPendingApproval`, `InvalidUserStatusTransition`, `CannotModifyProtectedUser`, `LastAdministratorCannotBeRemoved`, `UserNotActive`, `InvalidPasswordResetCode`, `SystemCatalogItemCannotBeDeleted` |
| Attention | `DeskMaxAdvisorsReached`, `AdvisorAlreadyAssigned`, `UserIsNotActiveAdvisor`, `AdvisorHasOpenDeskSession`, `DeskInUse`, `DeskInactive`, `DeskHasNoAdvisors`, `DeskNameAlreadyExists`, `DeskConcurrentModification`, `DeskOccupied`, `UserHasOpenDeskSession`, `AdvisorNotAssignedToDesk`, `DeskSessionRequired`, `DeskSessionClosed`, `TicketSequenceExhausted`, `TicketNotPending`, `TicketNotInAdvisorDesk`, `AdvisorHasAttentionInProgress`, `MemberRequiredToComplete`, `AttentionNotInProgress` |
| Members | `InvalidIdentification`, `MemberTooYoung`, `AddressLengthInvalid`, `InvalidMobilePhone`, `EmergencyPhoneEqualsPhone`, `MemberAlreadyRegistered`, `MemberHasCurrentMembership`, `MemberInactive` |
| Memberships | `PlanInactive`, `PlanNameAlreadyExists`, `PlanDataInvalid`, `PlanHasCurrentMemberships`, `SamePlan`, `MembershipNotCurrent`, `SamePaymentMethod`, `PaymentMethodInactive`, `PaymentAmountInvalid`, `MemberWithoutCurrentMembership` |
| Shared | `DateRangeInvalid`, `ImportFileTooLarge`, `ImportTooManyRows`, `ImportInvalidExtension` |
