# Contrato de API — v0

> Versión **v0** — F0-04 (solution-architect) · 2026-12-04. Es una propuesta para las fases F2/F3: los backend-developers la implementan y la ajustan, y la versión **v1** se congela en el gate G2.
> Relacionado: [criterios de aceptación](../requisitos/criterios-aceptacion.md) · [supuestos](../requisitos/supuestos.md) · [modelo de dominio](../arquitectura/modelo-dominio.md) · ADR-003 (JWE).

## 1. Convenciones

- **Base:** `https://localhost:44311` (local) o `http://localhost:4200` (Docker, vía nginx en el mismo origen).
- **AppServices.** ABP los publica en `/api/services/app/{Servicio}/{Metodo}`, donde `{Servicio}` es el nombre de la clase sin el sufijo `AppService`.
  - **Verbo por convención ABP:**

    | El método empieza con… | Verbo HTTP | Parámetros |
    |---|---|---|
    | `Get` | GET | query string |
    | `Update` / `Put` | PUT | body |
    | `Delete` / `Remove` | DELETE | query `?Id=` |
    | `Create` / `Add` / `Insert`, y cualquier otro nombre (`CreateOrEdit`, `Approve`, `Issue`, `Start`…) | POST | body JSON |

- **Controllers:**
  - `TokenAuth`: `/api/TokenAuth/{Accion}`.
  - Importación: `/api/import/...`.
  - Salud: `/health`.
  - Configuración de ABP: `/AbpUserConfiguration/GetAll`.
- **Respuesta (wrapper ABP):** `{ "result": …, "success": true, "error": null, "unAuthorizedRequest": false, "__abp": true }`.
- **Errores:** `{ "success": false, "error": { "message": "<texto localizado>", "details": …, "validationErrors": [...] } }`.
  - Códigos HTTP de ABP:
    - validación de DTO → **400**;
    - sin token o token inválido → **401**;
    - sin permiso → **403**;
    - entidad no encontrada → **404**;
    - `UserFriendlyException` (regla de negocio) → **500** con `error.message` localizado.
  - ⚠ Postman/QA deben asertar `success=false` y el mensaje, no sólo el status. Si se quiere 400 para las reglas de negocio, hace falta un filtro de excepciones propio (decisión de F3-01).
- **Paginación:** `SkipCount`, `MaxResultCount` (máx. 1000), `Sorting` → `PagedResultDto<T> { totalCount, items }`.
- **Tipos:**
  - fechas de negocio `date` como `"yyyy-MM-dd"` (`DateOnly`, o `DateTime` sólo fecha si NSwag lo requiere);
  - instantes en ISO-8601 UTC (`"2026-12-04T15:30:00Z"`); la UI los muestra en hora de Guayaquil;
  - montos `decimal` con 2 decimales.
- **DTOs:** heredan `EntityDto<int?>` (`EntityDto<long?>` para usuarios). `CreateOrEdit` decide por `Id.HasValue`.
- **Datos sensibles:** `Password`, `EmailAddress`/`Email`, `Identification` y `ResetCode` llevan `[DisableAuditing]` en los DTOs y nunca se loguean.
- **Autenticación:** `Authorization: Bearer <JWE>` en todo salvo lo marcado como *anónimo*.
- **Cabeceras del front:** `X-Correlation-Id` (vuelve en la respuesta), `X-Client-App`, `Accept-Language: es-EC`.
- En las tablas, **Roles** indica quién tiene el permiso según la matriz (§8). "Autenticado" = cualquier usuario con sesión.

---

## 2. Autenticación y cuenta

### 2.1 `TokenAuthController` (`/api/TokenAuth`)

| Método | Verbo + ruta | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| Authenticate | `POST /api/TokenAuth/Authenticate` | `AuthenticateModel` | `AuthenticateResultModel` | anónimo | — |
| Logout | `POST /api/TokenAuth/Logout` | — | — | autenticado | todos |

**DTOs:**

- `AuthenticateModel { userNameOrEmailAddress: string(≤256), password: string(≤128) [DisableAuditing], rememberClient: bool }`
- `AuthenticateResultModel { accessToken: string (JWE de 5 partes), encryptedAccessToken: string (para SignalR), expireInSeconds: int, userId: long }`

**Reglas:**

- Sólo usuarios `ACT`, sin lockout vigente.
- Crea un `UserSession` con el `jti`.
- El fallo se registra como Warning `Security`; el éxito, como Information.
- `Logout` cierra el `UserSession`, cierra la `DeskSession` y revoca el `jti`.

### 2.2 `AccountAppService` (`/api/services/app/Account`)

| Método | Verbo + ruta | Entrada | Salida | Permiso |
|---|---|---|---|---|
| SendPasswordResetCode | `POST …/Account/SendPasswordResetCode` | `SendPasswordResetCodeInput { emailAddress: string }` | — (siempre OK) | anónimo |
| ResetPassword | `POST …/Account/ResetPassword` | `ResetPasswordInput { userId: long, resetCode: string [DisableAuditing], password: string [DisableAuditing] }` | `ResetPasswordOutput { canLogin: bool, userName: string }` | anónimo |

- `Register` (auto-registro) **se elimina**.
- `IsTenantAvailable` no se usa (single-tenant).
- El enlace del correo es `{ClientRootAddress}account/reset-password?userId={id}&resetCode={code}`. El código vale 30 min y es de un solo uso (S-18).

### 2.3 Plantilla (se conservan)

| Servicio / método | Verbo + ruta | Permiso | Notas |
|---|---|---|---|
| `Session/GetCurrentLoginInformations` | GET | autenticado | Datos del usuario y de la app para el front |
| `User/ChangePassword` | POST | autenticado | `ChangePasswordDto { currentPassword, newPassword }`, con las reglas de REQ-B06 |
| `User/ChangeLanguage` | POST | autenticado | Sin uso funcional (sólo `es-EC`) |
| `User/ResetPassword` | POST | `Pages.Security.Users.Edit` | El Admin restablece la contraseña de otro usuario |
| `GET /AbpUserConfiguration/GetAll` | GET | anónimo / autenticado | Permisos concedidos y localización para el front |
| `GET /health` | GET | anónimo | PostgreSQL + app |

El resto del CRUD de `UserAppService` (`Create`, `Update`, `Delete`, `GetAll`, `Activate`, `DeActivate`, `GetRoles`) **se retira**: lo reemplaza `UserAdministration` (S-20).

---

## 3. Módulo Security

### 3.1 `UserAdministrationAppService` — tabla `user`

Ruta base: `/api/services/app/UserAdministration`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetAll | GET | `GetUsersInput` | `PagedResultDto<UserListDto>` | `Pages.Security.Users` | Admin (todos), Supervisor (sólo los suyos) |
| GetForEdit | GET | `EntityDto<long>` | `GetUserForEditOutput` | `Pages.Security.Users` | Admin, Supervisor (los suyos, sólo lectura) |
| CreateOrEdit | POST | `CreateOrEditUserDto` | `UserListDto` | crear: `.Create`; editar: `.Edit` | crear: Admin (→ ACT), Supervisor (→ PEN); editar: Admin |
| Delete | DELETE | `EntityDto<long>` | — | `.Delete` | Admin |
| Approve | POST | `EntityDto<long>` | `UserListDto` | `.Approve` | Admin |
| Reject | POST | `RejectUserInput` | `UserListDto` | `.Approve` | Admin |
| ChangeStatus | POST | `ChangeUserStatusInput` | `UserListDto` | `.ChangeStatus` | Admin |
| Unlock | POST | `EntityDto<long>` | `UserListDto` | `.ChangeStatus` | Admin |
| GetPendingApprovals | GET | `PagedAndSortedResultRequestDto` | `PagedResultDto<UserListDto>` | `.Approve` | Admin |
| GetAssignableRoles | GET | — | `ListResultDto<RoleLookupDto>` | `.Create` | Admin, Supervisor |

**DTOs:**

- `GetUsersInput : PagedAndSortedResultRequestDto { filter?: string, statusId?: string(3), roleName?: string, isLockedOut?: bool }`
  - `filter` busca con *contiene* en `UserName`, `Name` y `Surname`.
  - Si el filtro es un correo o una identificación completos, busca por **igualdad** (las columnas están cifradas).
- `UserListDto : EntityDto<long> { userName, name, surname, fullName, emailAddress, identification, roleName, statusId, statusDescription, isActive, isLockedOut, hasActiveSession, creatorUserId, creatorUserName, creationTime, approverUserName?, approvalTime?, rejectionReason?, lastLoginTime? }`
- `CreateOrEditUserDto : EntityDto<long?>`:

  | Campo | Tipo | Reglas |
  |---|---|---|
  | `userName` | string | 10–24, regex de `UserValidationRules` |
  | `name` | string | ≤64 |
  | `surname` | string | ≤64 |
  | `emailAddress` | string | ≤256, email, `[DisableAuditing]` |
  | `identification` | string | 10–13 dígitos, `[DisableAuditing]` |
  | `roleName` | string | `Supervisor` o `Asesor` |
  | `password?` | string | obligatoria al crear; `[DisableAuditing]` |

- `GetUserForEditOutput { user: CreateOrEditUserDto (sin password), statusId, assignableRoles: RoleLookupDto[] }`
- `RejectUserInput { id: long, reason: string(1..250) }`
- `ChangeUserStatusInput { id: long, statusId: "ACT" | "INA" | "BLO" }`
- `RoleLookupDto { id: int, name: string, displayName: string }`

**Reglas:**

- S-07, S-09 a S-14.
- **S-56 (protección del último administrador):**
  - nadie puede eliminarse, cambiar su propio estado ni su propio rol (`CannotModifyProtectedUser`);
  - `Delete`, `ChangeStatus` a `INA`/`BLO` y `CreateOrEdit` que quite el rol Admin se rechazan si el usuario es el **último `ACT` con rol Admin** (`LastAdministratorCannotBeRemoved`);
  - no se puede asignar el rol Admin por la API (`RoleNotAssignable`).
- El Supervisor llamando `CreateOrEdit` con `id` recibe 403.

### 3.2 `RoleAppService` — tabla `rol` (plantilla)

Ruta base: `/api/services/app/Role`. Permiso `Pages.Security.Roles`, sólo Admin.

| Método | Verbo | Entrada | Salida |
|---|---|---|---|
| GetAll | GET | `PagedRoleResultRequestDto` | `PagedResultDto<RoleDto>` |
| Get / GetRoleForEdit | GET | `EntityDto<int>` | `RoleDto` / `GetRoleForEditOutput` |
| GetAllPermissions | GET | — | `ListResultDto<PermissionDto>` |
| Create | POST | `CreateRoleDto` | `RoleDto` |
| Update | PUT | `RoleDto` | `RoleDto` |
| Delete | DELETE | `EntityDto<int>` | — |

Reglas (S-19):

- Los roles estáticos no se eliminan ni se renombran.
- Los permisos de los roles estáticos se re-sincronizan desde `RolePermissionMatrix` en cada seed.
- Los roles nuevos no son asignables a usuarios.

### 3.3 `UserStatusAppService` — tabla `userstatus` (catálogo)

Ruta base: `/api/services/app/UserStatus`. Hereda `CatalogAppServiceBase<UserStatus, string>`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetAll | GET | `GetCatalogInput` | `PagedResultDto<CatalogDto<string>>` | `Pages.Security.UserStatuses` | Admin |
| GetForEdit | GET | `EntityDto<string>` | `CatalogDto<string>` | idem | Admin |
| CreateOrEdit | POST | `CreateOrEditCatalogDto<string>` | `CatalogDto<string>` | `.Create` / `.Edit` | Admin |
| Delete | DELETE | `EntityDto<string>` | — | `.Delete` | Admin |
| GetLookup | GET | — | `ListResultDto<LookupDto<string>>` | autenticado (S-21) | todos |

**DTOs genéricos de catálogo** (los usan los 5 catálogos):

- `GetCatalogInput : PagedAndSortedResultRequestDto { filter?: string, isActive?: bool }`
- `CatalogDto<TKey> : EntityDto<TKey> { description: string, isActive: bool, isSystem: bool }`
- `CreateOrEditCatalogDto<TKey> { id: TKey, description: string, isActive: bool, isNew: bool }`
  - Para catálogos con PK de texto, `id` es el código y `isNew` distingue el alta de la edición.
  - Para PK `int` se usa `EntityDto<int?>`.
- `LookupDto<TKey> { id: TKey, displayName: string }`

Regla: los registros `isSystem` no se eliminan ni cambian de código (`SystemCatalogItemCannotBeDeleted`, S-50).

### 3.4 `MenuAppService` — menú desde la BD

Ruta base: `/api/services/app/Menu`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetMyMenu | GET | — | `ListResultDto<MenuItemDto>` (árbol) | autenticado | todos |
| GetAll | GET | `GetMenusInput { filter?, parentId? } : PagedAndSorted` | `PagedResultDto<MenuDto>` | `Pages.Security.Menus` | Admin |
| GetForEdit | GET | `EntityDto<int>` | `CreateOrEditMenuDto` | idem | Admin |
| CreateOrEdit | POST | `CreateOrEditMenuDto` | `MenuDto` | `.Create` / `.Edit` | Admin |
| Delete | DELETE | `EntityDto<int>` | — | `.Delete` | Admin |
| GetRoleMenus | GET | `EntityDto<int>` (roleId) | `RoleMenusDto { roleId, menuIds: int[] }` | `Pages.Security.Menus` | Admin |
| SetRoleMenus | POST | `SetRoleMenusInput { roleId: int, menuIds: int[] }` | — | `.Edit` | Admin |

**DTOs:**

- `MenuItemDto { id, parentId?, name (clave), displayName (localizado), route?, icon?, permissionName?, order, children: MenuItemDto[] }`
  - Lo arma `fn_menu_by_user` y luego se filtra por `permissionName`.
- `MenuDto : EntityDto<int> { name, displayName, route?, icon?, permissionName?, parentId?, parentName?, order, isActive }`
- `CreateOrEditMenuDto : EntityDto<int?> { name ≤100, route? ≤200, icon? ≤50, permissionName? ≤128, parentId?, order, isActive }`

### 3.5 `UserSessionAppService`

Ruta base: `/api/services/app/UserSession`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetAll | GET | `GetUserSessionsInput { userId?: long, onlyActive: bool } : PagedAndSorted` | `PagedResultDto<UserSessionDto>` | `Pages.Security.UserSessions` | Admin |
| Revoke | POST | `EntityDto<int>` | — | `.ChangeStatus` | Admin |

- `UserSessionDto : EntityDto<Guid> { userId, userName, issuedTime, expirationTime, logoutTime?, revokedTime?, revokedByUserName?, clientIpAddress?, isActive }`
- No se puede revocar la propia sesión actual (para eso está `Logout`).

### 3.6 `WelcomeAppService`

| Método | Verbo + ruta | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetSummary | `GET /api/services/app/Welcome/GetSummary` | — | `WelcomeSummaryDto` | autenticado | todos |

- `WelcomeSummaryDto`:
  - `user: { id, userName, name, surname, fullName, emailAddress, roleName, statusDescription, lastLoginTime?, creationTime }`
  - `businessDate: date`
  - `scope: "ALL" | "SUPERVISOR" | "ADVISOR"`
  - `attendedTicketsToday: int`
  - `assignedDesk?: { deskId, deskName }`: sólo Asesor.
  - `pendingApprovals: PendingUserDto[]`: Supervisor, sus `PEN`.
  - `recentRejections: PendingUserDto[]`: Supervisor, sus `REC` de los últimos 7 días.
  - `pendingApprovalsCount: int`: Admin, total de `PEN`.
- `PendingUserDto { id, userName, fullName, roleName, statusId, creationTime, rejectionReason? }`
- La resuelve `fn_welcome_summary`. Alcance del conteo según S-34.

---

## 4. Módulo Attention

### 4.1 `FrontDeskAppService` — tabla `frontdesk`

Ruta base: `/api/services/app/FrontDesk`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetAll | GET | `GetFrontDesksInput { filter?, isActive? } : PagedAndSorted` | `PagedResultDto<FrontDeskDto>` | `Pages.Attention.FrontDesks` | Admin |
| GetForEdit | GET | `EntityDto<int>` | `CreateOrEditFrontDeskDto` | idem | Admin |
| CreateOrEdit | POST | `CreateOrEditFrontDeskDto` | `FrontDeskDto` | `.Create` / `.Edit` | Admin |
| Delete | DELETE | `EntityDto<int>` | — | `.Delete` | Admin |
| ChangeStatus | POST | `ChangeFrontDeskStatusInput { id: int, isActive: bool }` | `FrontDeskDto` | `.ChangeStatus` | Admin |
| GetLookup | GET | `{ onlyActive: bool = true }` | `ListResultDto<LookupDto<int>>` | autenticado | todos |

- `FrontDeskDto : EntityDto<int> { name, isActive, assignedAdvisorsCount, hasOpenSession }`
- `CreateOrEditFrontDeskDto : EntityDto<int?> { name: string(1..50), isActive: bool }`
- Reglas: nombre único (`DeskNameAlreadyExists`); no se inactiva ni elimina en uso (`DeskInUse`, S-25).

### 4.2 `DeskAssignmentAppService` — tabla `userdesk`

Ruta base: `/api/services/app/DeskAssignment`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetDeskBoard | GET | — | `ListResultDto<DeskBoardItemDto>` | `Pages.Attention.DeskAssignments` | Supervisor |
| GetAll | GET | `GetDeskAssignmentsInput { deskId?, userId? } : PagedAndSorted` | `PagedResultDto<DeskAssignmentDto>` | idem | Supervisor |
| GetAssignableAdvisors | GET | — | `ListResultDto<AdvisorLookupDto>` (Asesores `ACT` sin punto) | idem | Supervisor |
| Assign | POST | `AssignAdvisorInput { deskId: int, userId: long }` | `DeskAssignmentDto` | `.Create` | Supervisor |
| Unassign | POST | `UnassignAdvisorInput { deskId: int, userId: long }` | — | `.Delete` | Supervisor |

**DTOs:**

- `DeskBoardItemDto { deskId, deskName, isActive, advisors: [{ userId, userName, fullName, statusId, hasOpenSession }], openSession?: { deskSessionId, userId, userName, startTime, lastHeartbeatTime } }`
- `DeskAssignmentDto : EntityDto<int> { deskId, deskName, userId, userName, fullName, creationTime, creatorUserName }`
- `AdvisorLookupDto { userId, userName, fullName }`

**Reglas:**

- `DeskMaxAdvisorsReached`, `AdvisorAlreadyAssigned`, `UserIsNotActiveAdvisor`, `AdvisorHasOpenDeskSession`, `DeskConcurrentModification` (ADR-006).
- Para el "Update" del CRUD: desasignar y volver a asignar (S-22).

### 4.3 `DeskSessionAppService`

Ruta base: `/api/services/app/DeskSession`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetMyCurrent | GET | — | `DeskSessionDto?` | `Pages.Attention.DeskSessions` | Asesor, Supervisor* |
| Open | POST | — (usa el punto asignado, S-22) | `DeskSessionDto` | idem | Asesor |
| Heartbeat | POST | — | `DeskSessionDto` | idem | Asesor |
| Close | POST | — | — | idem | Asesor |
| GetActive | GET | — | `ListResultDto<DeskSessionDto>` | `.ChangeStatus` | Supervisor |
| ForceClose | POST | `EntityDto<int>` | — | `.ChangeStatus` | Supervisor |

\* El Supervisor tiene el permiso base para ver las sesiones, pero el dominio sólo deja abrir sesión a asesores asignados (`AdvisorNotAssignedToDesk`).

- `DeskSessionDto : EntityDto<int> { deskId, deskName, userId, userName, startTime, lastHeartbeatTime, endTime?, endReason? }`
- Errores: `DeskOccupied` (incluye el usuario que ocupa el punto), `UserHasOpenDeskSession`, `DeskInactive`, `DeskSessionClosed`.

### 4.4 `AttentionTypeAppService` y `AttentionStatusAppService` — tablas `attentiontype` y `attentionstatus`

Ambos heredan `CatalogAppServiceBase` con los mismos métodos y DTOs de §3.3:

| Servicio | Clave | Permiso | Roles |
|---|---|---|---|
| `/api/services/app/AttentionType/*` | `string(3)` | `Pages.Attention.AttentionTypes[.Create/.Edit/.Delete]` | Admin; `GetLookup` para autenticados |
| `/api/services/app/AttentionStatus/*` | `int` | `Pages.Attention.AttentionStatuses[...]` | Admin; `GetLookup` para autenticados |

`AttentionStatus` agrega `code: string(3)` al DTO. Un tipo nuevo debe cumplir `^[A-Z]{3}$`.

### 4.5 `TicketAppService` — tabla `ticket`

Ruta base: `/api/services/app/Ticket`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| Issue | POST | `IssueTicketInput { attentionTypeId: string(3), deskId: int }` | `TicketDto` | `Pages.Attention.Tickets.Create` | Supervisor |
| GetTodayBoard | GET | `GetTodayBoardInput { deskId?, status?, onlyMine: bool }` | `ListResultDto<TicketDto>` | `Pages.Attention.Tickets` | Supervisor |
| GetAll | GET | `GetTicketsInput { from: date, to: date, deskId?, attentionTypeId?, code?, supervisorUserId? } : PagedAndSorted` | `PagedResultDto<TicketDto>` | idem | Supervisor |
| Get | GET | `EntityDto<int>` | `TicketDetailDto` | idem | Supervisor |
| Reassign | POST | `ReassignTicketInput { ticketId: int, deskId: int }` | `TicketDto` | `.Edit` | Supervisor |
| Annul | POST | `AnnulTicketInput { ticketId: int, reason: string(1..250) }` | `TicketDto` | `.Delete` | Supervisor |

**DTOs:**

- `TicketDto : EntityDto<int> { code, businessDate, issuedTime, attentionTypeId, attentionTypeDescription, deskId, deskName, supervisorUserId, supervisorName, status: "PENDING" | "IN_PROGRESS" | "FINISHED" | "ANNULLED" (derivado, S-29), advisorName?, memberFullName? }`
- `TicketDetailDto : TicketDto { attentions: AttentionDto[] }`

**Reglas:** `DeskInactive`, `DeskHasNoAdvisors`, `TicketSequenceExhausted`, `TicketNotPending` (ADR-005). `Annul` es la "D" del CRUD (S-48).

### 4.6 `AttentionAppService` — tabla `attention`

Ruta base: `/api/services/app/Attention`. Todas las operaciones de escritura exigen una sesión de punto activa (`DeskSessionRequired`, S-27).

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetMyQueue | GET | — | `ListResultDto<QueueItemDto>` | `Pages.Attention.Attentions` | Asesor |
| GetCurrent | GET | — | `TicketDetailDto?` (turno en curso del asesor) | idem | Asesor |
| GetAll | GET | `GetAttentionsInput { from, to, memberId?, statusId?, attentionTypeId? } : PagedAndSorted` | `PagedResultDto<AttentionDto>` (las del asesor) | idem | Asesor |
| Start | POST | `StartAttentionInput { ticketId: int }` | `AttentionDto` | `.Create` | Asesor |
| IdentifyMember | POST | `IdentifyMemberInput { attentionId: int, memberId: int }` | `AttentionDto` | `.Edit` | Asesor |
| AddProcess | POST | `AddProcessInput { ticketId: int, attentionTypeId: string(3) }` | `AttentionDto` | `.Create` | Asesor |
| Complete | POST | `EntityDto<int>` | `AttentionDto` | `.Edit` | Asesor |
| Annul | POST | `AnnulAttentionInput { attentionId: int, reason: string(1..250) }` | `AttentionDto` | `.Edit` | Asesor |

**DTOs:**

- `QueueItemDto { ticketId, code, attentionTypeId, attentionTypeDescription, issuedTime, waitingMinutes }`
- `AttentionDto : EntityDto<int> { ticketId, ticketCode, attentionTypeId, attentionTypeDescription, statusId, statusCode, statusDescription, memberId?, memberFullName?, advisorUserId?, advisorName?, startTime?, endTime?, annulmentReason? }`

**Errores:** `TicketNotInAdvisorDesk`, `AdvisorHasAttentionInProgress`, `MemberRequiredToComplete`, `AttentionNotInProgress`.

---

## 5. Módulo Members

### 5.1 `MemberAppService` — tabla `member`

Ruta base: `/api/services/app/Member`. Todo es sólo para Asesor.

| Método | Verbo | Entrada | Salida | Permiso |
|---|---|---|---|---|
| GetAll | GET | `GetMembersInput { filter?, isActive? } : PagedAndSorted` | `PagedResultDto<MemberListDto>` | `Pages.Members.Members` |
| GetForEdit | GET | `EntityDto<int>` | `CreateOrEditMemberDto` | idem |
| GetByIdentification | GET | `GetByIdentificationInput { identification: string }` | `MemberDto?` | idem |
| GetHistory | GET | `EntityDto<int>` | `MemberHistoryDto` | idem |
| CreateOrEdit | POST | `CreateOrEditMemberDto` | `MemberDto` | `.Create` / `.Edit` |
| ChangeStatus | POST | `ChangeMemberStatusInput { id: int, isActive: bool }` | `MemberDto` | `.ChangeStatus` |
| Delete | DELETE | `EntityDto<int>` | — | `.Delete` |

**DTOs:**

- `CreateOrEditMemberDto : EntityDto<int?>`:

  | Campo | Tipo | Reglas |
  |---|---|---|
  | `firstName` | string | 1..50 |
  | `lastName` | string | 1..50 |
  | `identification` | string | 10–13 dígitos; `[DisableAuditing]`; se ignora al editar (S-36) |
  | `birthDate` | date | edad ≥ 16 |
  | `email` | string | ≤120, email; `[DisableAuditing]` |
  | `phone` | string | `^09\d{8}$` |
  | `address` | string | 15..120 |
  | `emergencyContactName` | string | 1..100 |
  | `emergencyContactPhone` | string | `^09\d{8}$`, distinto de `phone` |

- `MemberDto : EntityDto<int>`: los campos de arriba + `fullName`, `registrationDate`, `isActive`, `currentMembership?: MembershipDto`.
- `MemberListDto : EntityDto<int> { fullName, firstName, lastName, identification, email, phone, isActive, currentPlanName?, currentMembershipStatusId?, currentMembershipEndDate? }`
- `MemberHistoryDto { member: MemberDto, memberships: MembershipDto[], payments: PaymentDto[], paymentMethodChanges: PaymentMethodChangeDto[], attentions: AttentionDto[] }`

**Reglas:**

- REQ-B10 a B14, R12 y S-35 a S-38.
- `filter` busca con *contiene* en los nombres; si son 10–13 dígitos, busca la identificación por **igualdad**.
- Errores: `MemberAlreadyRegistered`, `MemberHasCurrentMembership` (al eliminar).

---

## 6. Módulo Memberships

### 6.1 `PlanAppService` — tabla `plan` (con beneficios)

Ruta base: `/api/services/app/Plan`.

| Método | Verbo | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| GetAll | GET | `GetPlansInput { filter?, isActive? } : PagedAndSorted` | `PagedResultDto<PlanDto>` | `Pages.Memberships.Plans` | Admin |
| GetForEdit | GET | `EntityDto<int>` | `CreateOrEditPlanDto` | idem | Admin |
| CreateOrEdit | POST | `CreateOrEditPlanDto` | `PlanDto` | `.Create` / `.Edit` | Admin |
| Delete | DELETE | `EntityDto<int>` | — | `.Delete` | Admin |
| GetLookup | GET | — | `ListResultDto<PlanDto>` (activos, con beneficios) | autenticado | todos |

- `PlanDto : EntityDto<int> { name, description, durationMonths, price, isActive, benefits: BenefitDto[] }`
- `CreateOrEditPlanDto : EntityDto<int?> { name: 1..100, description: ≤150, durationMonths: 1..36, price: >0 (10,2), isActive, benefits: [{ id?: int, name: 1..50 }] }`
  - Los beneficios que no vienen en la lista se eliminan de forma lógica.
- Errores: `PlanNameAlreadyExists`, `PlanDataInvalid`, `PlanHasCurrentMemberships`.

### 6.2 `BenefitAppService` — tabla `benefit`

Ruta base: `/api/services/app/Benefit`. Permiso `Pages.Memberships.Benefits[.Create/.Edit/.Delete]`, sólo Admin. Delega en el agregado `Plan` (`Plan.AddBenefit/RenameBenefit/RemoveBenefit`).

| Método | Verbo | Entrada | Salida |
|---|---|---|---|
| GetAll | GET | `GetBenefitsInput { planId?, filter? } : PagedAndSorted` | `PagedResultDto<BenefitDto>` |
| GetForEdit | GET | `EntityDto<int>` | `CreateOrEditBenefitDto` |
| CreateOrEdit | POST | `CreateOrEditBenefitDto : EntityDto<int?> { planId: int, name: 1..50 }` | `BenefitDto` |
| Delete | DELETE | `EntityDto<int>` | — |

- `BenefitDto : EntityDto<int> { planId, planName, name }`

### 6.3 `MembershipStatusAppService` y `PaymentMethodAppService` — tablas `membershipstatus` y `methodpayment`

Heredan `CatalogAppServiceBase` (§3.3).

| Servicio | Clave | Permiso | Roles |
|---|---|---|---|
| `/api/services/app/MembershipStatus/*` | `string(3)` | `Pages.Memberships.MembershipStatuses[...]` | Admin; `GetLookup` para autenticados |
| `/api/services/app/PaymentMethod/*` | `int` | `Pages.Memberships.PaymentMethods[...]` | Admin; `GetLookup` (sólo activas) para autenticados |

### 6.4 `MembershipAppService` — tabla `membership`

Ruta base: `/api/services/app/Membership`. Todo es sólo para Asesor.

| Método | Verbo | Entrada | Salida | Permiso |
|---|---|---|---|---|
| GetAll | GET | `GetMembershipsInput { memberId?, statusId?, planId? } : PagedAndSorted` | `PagedResultDto<MembershipDto>` | `Pages.Memberships.Memberships` |
| Get | GET | `EntityDto<int>` | `MembershipDto` | idem |
| GetCurrentByMember | GET | `EntityDto<int>` (memberId) | `MembershipDto?` | idem |
| GetPaymentMethodChanges | GET | `EntityDto<int>` (membershipId) | `ListResultDto<PaymentMethodChangeDto>` | idem |
| Enroll | POST | `EnrollInput` | `EnrollOutput` | `.Create` |
| ChangePlan | POST | `ChangePlanInput { membershipId: int, newPlanId: int }` | `MembershipDto` (la nueva `CPL`) | `.Edit` |
| ChangePaymentMethod | POST | `ChangePaymentMethodInput { membershipId: int, paymentMethodId: int }` | `MembershipDto` | `.Edit` |
| Cancel | POST | `CancelMembershipInput { membershipId: int, reason?: string(≤250) }` | `MembershipDto` | `.ChangeStatus` |

**DTOs:**

- `EnrollInput { memberId?: int, member?: CreateOrEditMemberDto, planId: int, paymentMethodId: int }`
  - Hay que enviar exactamente uno de `memberId` o `member`.
  - Es atómico: socio + membresía + pago inicial por el precio del plan (S-42).
- `EnrollOutput { memberId: int, membership: MembershipDto, paymentId: int }`
- `MembershipDto : EntityDto<int> { memberId, memberFullName, planId, planName, statusId, statusDescription, paymentMethodId, paymentMethodDescription, startDate, endDate, previousMembershipId?, cancellationDate?, cancellationReason?, isCurrent, isExpired }`
- `PaymentMethodChangeDto : EntityDto<int> { membershipId, previousPaymentMethodDescription, newPaymentMethodDescription, changedByUserId, changedByUserName, changeTime }`

**Reglas:**

- REQ-B20 a B22, S-41 a S-46.
- **No hay `Delete`**: la "D" del CRUD es `Cancel` (S-48).
- Errores: `MemberHasCurrentMembership`, `PlanInactive`, `MemberInactive`, `SamePlan`, `MembershipNotCurrent`, `SamePaymentMethod`, `PaymentMethodInactive`.

### 6.5 `PaymentAppService` — tabla `payment`

Ruta base: `/api/services/app/Payment`. Todo es sólo para Asesor.

| Método | Verbo | Entrada | Salida | Permiso |
|---|---|---|---|---|
| GetAll | GET | `GetPaymentsInput { memberId?, membershipId?, from?: date, to?: date } : PagedAndSorted` | `PagedResultDto<PaymentDto>` | `Pages.Memberships.Payments` |
| Get | GET | `EntityDto<int>` | `PaymentDto` | idem |
| Create | POST | `CreatePaymentInput { memberId: int, amount: decimal(10,2) > 0, paymentMethodId?: int }` | `PaymentDto` | `.Create` |
| Delete | DELETE | `EntityDto<int>` (anula: borrado lógico) | — | `.Delete` |

- `PaymentDto : EntityDto<int> { memberId, memberFullName, membershipId, planName, paymentMethodId, paymentMethodDescription, amount, paymentDate, creatorUserName }`
- No hay edición (S-47). Errores: `PaymentAmountInvalid`, `MemberWithoutCurrentMembership`.

---

## 7. Módulo Dashboard e importación

### 7.1 `DashboardAppService`

Ruta base: `/api/services/app/Dashboard`. Permiso `Pages.Dashboard`, sólo Admin.

| Método | Verbo | Entrada | Salida |
|---|---|---|---|
| GetUserIndicators | GET | — | `UserIndicatorsDto` |
| GetDeskIndicators | GET | `DateRangeInput { from: date, to: date }` | `ListResultDto<DeskIndicatorDto>` |
| GetStaffIndicators | GET | `DateRangeInput` | `StaffIndicatorsDto` |

**DTOs:**

- `DateRangeInput { from: date, to: date }`
  - Por defecto, hoy.
  - `from ≤ to` y como máximo 366 días; si no, `DateRangeInvalid` (S-53).
- `UserIndicatorsDto { total, active, inactive, pending, rejected, blocked, lockedOut, withActiveSession, withoutActiveSession, byRole: [{ roleName, total, active, inactive, pending, blocked, lockedOut, withActiveSession }] }`
  - La resuelve `fn_dashboard_user_indicators(p_now)`.
- `DeskIndicatorDto { deskId, deskName, isActive, assignedAdvisors, hasOpenSession, ticketsIssued, ticketsAttended, ticketsAnnulled, ticketsPending, avgWaitMinutes, avgAttentionMinutes, byAttentionType: [{ attentionTypeId, count }] }`
  - La resuelve `fn_dashboard_desk_indicators`.
- `StaffIndicatorsDto`, resuelta por `fn_dashboard_staff_indicators`:
  - `advisors: [{ userId, userName, fullName, statusId, deskName?, hasActiveSession, attentionsCompleted, attentionsAnnulled, avgAttentionMinutes }]`
  - `supervisors: [{ userId, userName, fullName, statusId, hasActiveSession, ticketsIssued, usersCreated, usersPending }]`

### 7.2 `ImportController` (Web.Core)

| Acción | Verbo + ruta | Entrada | Salida | Permiso | Roles |
|---|---|---|---|---|---|
| Importar usuarios | `POST /api/import/users` | `multipart/form-data` (`file`: `.xlsx`/`.csv`, ≤5 MB, ≤1000 filas) | `ImportResultDto` | `Pages.Security.Users.Import` | Admin (→ ACT), Supervisor (→ PEN) |
| Plantilla de usuarios | `GET /api/import/users/template?format=xlsx\|csv` | — | archivo | idem | Admin, Supervisor |
| Importar socios | `POST /api/import/members` | `multipart/form-data` (`file`) | `ImportResultDto` | `Pages.Members.Members.Import` | Asesor |
| Plantilla de socios | `GET /api/import/members/template?format=xlsx\|csv` | — | archivo | idem | Asesor |

- `ImportResultDto { total: int, succeeded: int, failed: int, errors: [{ row: int, field?: string, message: string }] }`
- Columnas de usuarios: `UserName, Name, Surname, EmailAddress, Identification, Role, Password (opcional)`.
- Columnas de socios: `Identification, FirstName, LastName, BirthDate (yyyy-MM-dd), Address, Phone, Email, EmergencyContactName, EmergencyContactPhone`.
- Se procesa con una UoW por fila y los mismos managers que el alta manual. Las filas de usuario sin contraseña reciben una generada y un correo de restablecimiento.
- Las reglas de S-56 aplican: una importación no puede tocar al último administrador.
- Errores previos al procesamiento: `ImportFileTooLarge`, `ImportTooManyRows`, `ImportInvalidExtension`.

---

## 8. Árbol de permisos y matriz rol → permiso

Constantes en `Core/Authorization/PermissionNames.cs` (`Pages_{Modulo}_{Recurso}[_Accion]`), nodos en `ProjectAuthorizationProvider` y asignación en `RolePermissionMatrix`, que aplica `RolePermissionSyncBuilder` en cada seed. Los permisos de la plantilla `Pages.Users`, `Pages.Users.Activation` y `Pages.Roles` **se retiran** (S-20).

**Regla de matriz:** el **Admin no tiene** permisos de procesos de atención (`Tickets`, `DeskAssignments`, `DeskSessions`, `Attentions`) ni de socios (`Pages.Members.*`, `Memberships.Memberships`, `Memberships.Payments`) — "SOLO ASESOR" (S-08). Sí tiene los nodos de agrupación y los datos maestros de esos módulos.

| Permiso | Admin | Supervisor | Asesor | Usado por |
|---|:-:|:-:|:-:|---|
| `Pages.Dashboard` | ✓ | | | Dashboard/* |
| **`Pages.Security`** (grupo) | ✓ | ✓ | | menú |
| `Pages.Security.Users` | ✓ | ✓ ¹ | | UserAdministration GetAll/GetForEdit |
| `Pages.Security.Users.Create` | ✓ | ✓ ² | | CreateOrEdit (alta), GetAssignableRoles |
| `Pages.Security.Users.Edit` | ✓ | | | CreateOrEdit (edición), User/ResetPassword |
| `Pages.Security.Users.Delete` | ✓ | | | Delete |
| `Pages.Security.Users.Approve` | ✓ | | | Approve, Reject, GetPendingApprovals |
| `Pages.Security.Users.ChangeStatus` | ✓ | | | ChangeStatus, Unlock |
| `Pages.Security.Users.Import` | ✓ | ✓ ² | | `api/import/users` |
| `Pages.Security.Roles` | ✓ | | | Role/* |
| `Pages.Security.UserStatuses` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | UserStatus/* |
| `Pages.Security.Menus` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | Menu CRUD, Get/SetRoleMenus |
| `Pages.Security.UserSessions` (+ `.ChangeStatus`) | ✓ | | | UserSession GetAll / Revoke |
| **`Pages.Attention`** (grupo) | ✓ ³ | ✓ | ✓ | menú |
| `Pages.Attention.FrontDesks` (+ `.Create` `.Edit` `.Delete` `.ChangeStatus`) | ✓ | | | FrontDesk/* |
| `Pages.Attention.AttentionTypes` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | AttentionType/* |
| `Pages.Attention.AttentionStatuses` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | AttentionStatus/* |
| `Pages.Attention.DeskAssignments` | | ✓ | | GetDeskBoard, GetAll, GetAssignableAdvisors |
| `Pages.Attention.DeskAssignments.Create` | | ✓ | | Assign |
| `Pages.Attention.DeskAssignments.Delete` | | ✓ | | Unassign |
| `Pages.Attention.DeskSessions` | | ✓ ⁴ | ✓ | GetMyCurrent, Open, Heartbeat, Close |
| `Pages.Attention.DeskSessions.ChangeStatus` | | ✓ | | GetActive, ForceClose |
| `Pages.Attention.Tickets` | | ✓ | | GetTodayBoard, GetAll, Get |
| `Pages.Attention.Tickets.Create` | | ✓ | | Issue |
| `Pages.Attention.Tickets.Edit` | | ✓ | | Reassign |
| `Pages.Attention.Tickets.Delete` | | ✓ | | Annul |
| `Pages.Attention.Attentions` | | | ✓ | GetMyQueue, GetCurrent, GetAll |
| `Pages.Attention.Attentions.Create` | | | ✓ | Start, AddProcess |
| `Pages.Attention.Attentions.Edit` | | | ✓ | IdentifyMember, Complete, Annul |
| **`Pages.Members`** (grupo) | | | ✓ | menú |
| `Pages.Members.Members` | | | ✓ | GetAll, GetForEdit, GetByIdentification, GetHistory |
| `Pages.Members.Members.Create` | | | ✓ | CreateOrEdit (alta) |
| `Pages.Members.Members.Edit` | | | ✓ | CreateOrEdit (edición) |
| `Pages.Members.Members.Delete` | | | ✓ | Delete |
| `Pages.Members.Members.ChangeStatus` | | | ✓ | ChangeStatus |
| `Pages.Members.Members.Import` | | | ✓ | `api/import/members` |
| **`Pages.Memberships`** (grupo) | ✓ | | ✓ | menú |
| `Pages.Memberships.Plans` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | Plan/* (GetLookup: autenticado) |
| `Pages.Memberships.Benefits` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | Benefit/* |
| `Pages.Memberships.MembershipStatuses` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | MembershipStatus/* |
| `Pages.Memberships.PaymentMethods` (+ `.Create` `.Edit` `.Delete`) | ✓ | | | PaymentMethod/* |
| `Pages.Memberships.Memberships` | | | ✓ | GetAll, Get, GetCurrentByMember, GetPaymentMethodChanges |
| `Pages.Memberships.Memberships.Create` | | | ✓ | Enroll |
| `Pages.Memberships.Memberships.Edit` | | | ✓ | ChangePlan, ChangePaymentMethod |
| `Pages.Memberships.Memberships.ChangeStatus` | | | ✓ | Cancel |
| `Pages.Memberships.Payments` | | | ✓ | GetAll, Get |
| `Pages.Memberships.Payments.Create` | | | ✓ | Create |
| `Pages.Memberships.Payments.Delete` | | | ✓ | Delete (anular) |
| *(sin permiso: autenticado)* | ✓ | ✓ | ✓ | Welcome/GetSummary, Menu/GetMyMenu, `*/GetLookup`, Session, User/ChangePassword, TokenAuth/Logout |

Notas:

1. El Supervisor sólo ve los usuarios que **él creó**. El filtro está en la consulta (`CreatorUserId = AbpSession.UserId`), no sólo en la UI.
2. Lo que crea o importa el Supervisor queda `PEN`. `UserAdministrationManager` lo decide según si el creador tiene `Pages.Security.Users.Approve`.
3. Para el Admin, `Pages.Attention` sólo da acceso a los datos maestros (puntos y catálogos de atención), **no** a turnos, asignaciones, sesiones ni atenciones (S-08, pregunta P-01).
4. El Supervisor tiene el permiso base de `DeskSessions` para consultar. El dominio impide que abra sesión porque no es asesor asignado.

**Prueba de la matriz (F3-07):** una prueba por AppService y rol. El permiso concedido responde OK; el no concedido lanza `AbpAuthorizationException` (403 en Postman, carpeta 19).

---

## 9. Pendiente para v1 (gate G2)

- Confirmar las preguntas P-01 a P-07 (`supuestos.md`) y ajustar la matriz y los DTOs.
- Decidir el código HTTP de `UserFriendlyException` (500 por defecto de ABP vs 400 con un filtro propio).
- Confirmar cómo serializa NSwag `DateOnly` (o usar `DateTime` sólo fecha).
- Eventos SignalR, si se agregan (p. ej. refrescar la cola del asesor al emitir un turno). No forman parte de v0: la cola se refresca por consulta.
