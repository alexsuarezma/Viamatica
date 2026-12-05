# Criterios de aceptación (REQ-xx)

> Versión 1.0 — F0-04 (solution-architect) · 2026-12-04
> Fuentes: `prueba-netcore-angular.md` (enunciado), `AI/PLAN-DESARROLLO.md`, supuestos en [`supuestos.md`](supuestos.md) (`S-xx`).
> Relación REQ → tarea → prueba: [`trazabilidad.md`](trazabilidad.md).

## Convenciones

- **Grupos.**
  - **R**: reglas de negocio y esquema.
  - **B**: backend (API).
  - **N**: notas técnicas obligatorias del backend.
  - **UI**: interfaces.
  - **C**: consideraciones de frontend.
  - **E**: entrega.
- **Fuente.**
  - Sección del enunciado de la que sale el REQ.
  - *Derivado* = no está escrito tal cual, pero hace falta para cumplir otro REQ; se indica de cuál.
- **Prioridad (MoSCoW).**
  - **Must**: obligatorio del enunciado, o necesario para cumplir uno.
  - **Should**: mejora derivada del plan.
  - **Could**: el enunciado lo marca "(Opcional)".
- **Criterios.**
  - Formato **Dado / Cuando / Entonces**, verificables con prueba automática o recorrido manual.
  - Los ejemplos de contraseña son valores ficticios de prueba.
  - "Rechaza con `Clave`" significa que la API responde `success=false` con el mensaje localizado de esa clave (ver nota de códigos HTTP en `docs/api/contrato-api.md`) y que no persiste nada.
- **Fecha de referencia.** Salvo que se indique otra cosa, los ejemplos asumen que la fecha de negocio (`America/Guayaquil`) es **2026-12-04** (S-03).
- **Usuarios demo.** `administrador01` (Admin), `supervisor01` (Supervisor), `asesor0001` y `asesor0002` (Asesor).

## Resumen

| Grupo | Cantidad | IDs |
|---|---|---|
| R — Reglas y esquema | 14 | REQ-R01 … REQ-R14 |
| B — Backend | 29 | REQ-B01 … REQ-B29 |
| N — Notas técnicas | 6 | REQ-N01 … REQ-N06 |
| UI — Interfaces | 24 | REQ-UI01 … REQ-UI24 |
| C — Consideraciones de frontend | 7 | REQ-C01 … REQ-C07 |
| E — Entrega | 9 | REQ-E01 … REQ-E09 |
| **Total** | **89** | |

---

## R — Reglas de negocio y esquema

### REQ-R01 · Esquema de datos de gestión de atención
**Fuente:** Esquema de base de datos · **Roles:** — · **Prioridad:** Must

Las 16 tablas del enunciado (`rol`, `userstatus`, `user`, `userdesk`, `frontdesk`, `ticket`, `attentiontype`, `attentionstatus`, `attention`, `member`, `payment`, `membershipstatus`, `methodpayment`, `membership`, `plan`, `benefit`) y sus relaciones existen en el modelo. Se permiten extensiones porque el enunciado dice "se puede modificar"; el mapeo completo está en `docs/arquitectura/modelo-dominio.md`.

- **CA1.** **Dado** una base PostgreSQL vacía, **cuando** se ejecuta el Migrator, **entonces** se crean las tablas físicas de las 16 tablas del enunciado y las de soporte, con las FKs del diagrama del enunciado.
- **CA2.** **Dado** el Migrator ya ejecutado, **cuando** se ejecuta otra vez, **entonces** termina sin error y no duplica datos semilla.
- **CA3.** **Dado** el documento `modelo-dominio.md`, **cuando** se revisa, **entonces** cada tabla y columna del enunciado tiene su entidad, propiedad y tabla física correspondiente.

### REQ-R02 · Tipos de usuario y roles
**Fuente:** Reglas de negocio ("administradores, supervisores, asesores y socios") · **Roles:** todos · **Prioridad:** Must

Existen los roles estáticos **Administrador** (`Admin`), **Supervisor** y **Asesor**. Los **socios** se registran como entidad y no inician sesión (S-06). Cada usuario tiene un solo rol (S-07).

- **CA1.** **Dado** el seed ejecutado, **cuando** se consultan los roles, **entonces** existen `Admin`, `Supervisor` y `Asesor`, marcados como estáticos.
- **CA2.** **Dado** el seed ejecutado, **cuando** `administrador01` inicia sesión con la contraseña de `App__AdminPassword`, **entonces** obtiene un token. El usuario `admin` con `123qwe` ya no existe.
- **CA3.** **Dado** un Administrador, **cuando** crea un usuario con dos roles o con el rol `Admin`, **entonces** la API rechaza con `RoleNotAssignable`.
- **CA4.** **Dado** un socio registrado, **cuando** se intenta iniciar sesión con su identificación o su correo, **entonces** el login falla: los socios no tienen credenciales.

### REQ-R03 · Máximo 2 asesores por punto de atención
**Fuente:** Reglas de negocio ("máximo de 2 usuarios asignados") · **Roles:** Supervisor · **Prioridad:** Must

Un punto tiene como máximo 2 asesores `ACT` asignados (S-23). Un asesor está asignado a un solo punto (S-22).

- **CA1.** **Dado** un punto activo con 2 asesores `ACT` asignados, **cuando** el Supervisor asigna un tercero, **entonces** la API rechaza con `DeskMaxAdvisorsReached`.
- **CA2.** **Dado** un punto con 1 asesor, **cuando** dos supervisores asignan a la vez dos asesores distintos, **entonces** sólo una asignación tiene éxito, o ambas si el total no pasa de 2. Nunca queda con 3 (concurrencia optimista `xmin`, ADR-006).
- **CA3.** **Dado** un asesor ya asignado al punto A, **cuando** se lo asigna al punto B, **entonces** la API rechaza con `AdvisorAlreadyAssigned`.
- **CA4.** **Dado** un punto con 2 asesores `ACT` y un tercero `INA` asignado, **cuando** el Admin reactiva al tercero, **entonces** la API rechaza con `DeskMaxAdvisorsReached` (S-23).

### REQ-R04 · Uso exclusivo del punto de atención
**Fuente:** Reglas de negocio ("no pueden acceder ni realizar actividades en el punto al mismo tiempo") · **Roles:** Asesor, Supervisor · **Prioridad:** Must

Dos usuarios nunca tienen a la vez una sesión de punto abierta en el mismo punto, y un usuario no tiene dos sesiones de punto abiertas (S-26).

- **CA1.** **Dado** `asesor0001` con sesión abierta en el punto P1, **cuando** `asesor0002` (también asignado a P1) intenta abrir sesión en P1, **entonces** la API rechaza con `DeskOccupied` e informa quién lo ocupa.
- **CA2.** **Dado** dos solicitudes simultáneas de apertura en P1, **cuando** se procesan, **entonces** sólo una crea la sesión y la otra falla. El índice único parcial `(DeskId) WHERE EndTime IS NULL` lo garantiza (ADR-006).
- **CA3.** **Dado** una sesión en P1 sin heartbeat hace más de 15 min, **cuando** otro asesor asignado abre sesión en P1, **entonces** la sesión vieja se cierra como abandonada y la nueva se abre.
- **CA4.** **Dado** un asesor sin sesión de punto, **cuando** intenta tomar un turno, **entonces** la API rechaza con `DeskSessionRequired` (S-27).

### REQ-R05 · El Supervisor asigna asesores a puntos de atención
**Fuente:** Reglas de negocio · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** un Supervisor, un punto activo con cupo y un asesor `ACT` sin punto, **cuando** asigna el asesor, **entonces** se crea la asignación (`UserDesk`) y aparece en el tablero de puntos.
- **CA2.** **Dado** un asesor asignado sin sesión abierta, **cuando** el Supervisor lo desasigna, **entonces** la asignación se elimina de forma lógica y el cupo queda libre.
- **CA3.** **Dado** un asesor con sesión abierta en su punto, **cuando** el Supervisor lo desasigna, **entonces** la API rechaza con `AdvisorHasOpenDeskSession` (S-24).
- **CA4.** **Dado** un usuario con rol Supervisor, o un asesor en estado `PEN`/`INA`, **cuando** se lo intenta asignar, **entonces** la API rechaza con `UserIsNotActiveAdvisor`.
- **CA5.** **Dado** un Administrador o un Asesor, **cuando** llaman a `DeskAssignment/Assign`, **entonces** reciben error de autorización (403).

### REQ-R06 · El Supervisor asigna turnos por punto
**Fuente:** Reglas de negocio · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** un Supervisor y un punto activo con al menos un asesor asignado, **cuando** emite un turno de tipo `INS` para ese punto, **entonces** se crea el turno con código, punto, tipo, `SupervisorUserId` = él, hora de emisión, y una atención inicial `PEN` (S-28).
- **CA2.** **Dado** un punto inactivo o sin asesores, **cuando** se emite un turno para él, **entonces** la API rechaza con `DeskInactive` o `DeskHasNoAdvisors`.
- **CA3.** **Dado** un turno *Pendiente*, **cuando** el Supervisor lo reasigna a otro punto válido, **entonces** cambia el `DeskId` y conserva el código.
- **CA4.** **Dado** un turno *En atención* o *Finalizado*, **cuando** se intenta reasignar o anular, **entonces** la API rechaza con `TicketNotPending`.

### REQ-R07 · El Asesor atiende los turnos de su punto
**Fuente:** Reglas de negocio ("los asesores manejan los turnos") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un asesor con sesión abierta en P1, **cuando** consulta su cola, **entonces** ve sólo los turnos del día de P1 en estado *Pendiente*, ordenados por hora de emisión.
- **CA2.** **Dado** un turno pendiente de P1, **cuando** el asesor lo toma, **entonces** la atención pasa a `ATE` con `AdvisorUserId` = él y `StartTime` = ahora.
- **CA3.** **Dado** un turno de otro punto, **cuando** el asesor intenta tomarlo, **entonces** la API rechaza con `TicketNotInAdvisorDesk`.
- **CA4.** **Dado** un asesor con una atención `ATE` en curso, **cuando** toma otro turno, **entonces** la API rechaza con `AdvisorHasAttentionInProgress` (S-32).

### REQ-R08 · El Asesor registra socios y busca por identificación
**Fuente:** Reglas de negocio ("si un socio ya se registró, se debe buscar por identificación") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un socio registrado con identificación `0912345678`, **cuando** el asesor busca por `0912345678`, **entonces** obtiene sus datos y su membresía vigente, si la tiene.
- **CA2.** **Dado** una identificación no registrada, **cuando** el asesor la busca, **entonces** la API responde vacío (`null`) sin error y la UI ofrece registrar al socio.
- **CA3.** **Dado** la búsqueda por identificación, **cuando** se inspecciona la consulta SQL, **entonces** es por igualdad sobre el valor cifrado, sin `LIKE` (ADR-002).

### REQ-R09 · Catálogo de procesos de atención
**Fuente:** Reglas de negocio (los 5 procesos) · **Roles:** Asesor · **Prioridad:** Must

Los tipos de atención son `INS` Inscripción, `PAG` Pago de membresía, `CPL` Cambio de plan, `CFP` Cambio de forma de pago y `CAN` Cancelación de membresía.

- **CA1.** **Dado** el seed ejecutado, **cuando** se consulta `AttentionType/GetLookup`, **entonces** devuelve exactamente esos 5 tipos con su descripción en español.
- **CA2.** **Dado** una atención en curso, **cuando** el asesor agrega otro proceso del mismo turno (p. ej. `PAG` después de `INS`), **entonces** se crea una nueva atención del mismo turno y socio (S-28).
- **CA3.** **Dado** un tipo de sistema (p. ej. `INS`), **cuando** el Admin intenta eliminarlo, **entonces** la API rechaza con `SystemCatalogItemCannotBeDeleted` (S-50).

### REQ-R10 · Inscripción a un plan de membresía
**Fuente:** Reglas de negocio (proceso 1) · **Roles:** Asesor · **Prioridad:** Must

La inscripción registra los datos personales del socio (o lo toma si ya existe), el plan y la forma de pago, todo en una transacción (S-42).

- **CA1.** **Dado** una persona no registrada con datos válidos, un plan activo de 3 meses y la forma de pago "Efectivo", **cuando** el asesor la inscribe el 2026-12-04, **entonces** se crean: el socio; una membresía `ACT` con `StartDate` 2026-12-04, `EndDate` 2027-03-04 y la forma de pago elegida; y un pago por el precio del plan.
- **CA2.** **Dado** un socio existente sin membresía vigente, **cuando** se lo inscribe, **entonces** se reutiliza el socio y se crean la membresía y el pago.
- **CA3.** **Dado** un socio con membresía vigente (`ACT` o `CPL`), **cuando** se lo inscribe, **entonces** la API rechaza con `MemberHasCurrentMembership`.
- **CA4.** **Dado** datos del socio inválidos (p. ej. menor de 16), **cuando** se inscribe, **entonces** no se crea ni el socio, ni la membresía, ni el pago (atomicidad).
- **CA5.** **Dado** un plan inactivo, **cuando** se inscribe con él, **entonces** la API rechaza con `PlanInactive`.

### REQ-R11 · Registro de pagos
**Fuente:** Reglas de negocio (proceso 2 "Pagos") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un socio con membresía vigente, **cuando** el asesor registra un pago de 45.50, **entonces** se crea un pago ligado a la membresía, con la forma de pago de la membresía (o la indicada) y `PaymentDate` = ahora.
- **CA2.** **Dado** un monto de 0 o negativo, o con más de 2 decimales, **cuando** se registra, **entonces** la API rechaza con `PaymentAmountInvalid`.
- **CA3.** **Dado** un socio sin membresía vigente, **cuando** se registra un pago, **entonces** la API rechaza con `MemberWithoutCurrentMembership` (S-47).
- **CA4.** **Dado** un pago registrado, **cuando** el asesor lo anula, **entonces** queda borrado de forma lógica (`IsDeleted = true`, con `DeleterUserId` y `DeletionTime`) y desaparece de los listados.

### REQ-R12 · El socio se registra una sola vez
**Fuente:** Reglas de negocio ("los socios solo pueden registrarse una vez y se validan por su número de identificación") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un socio con identificación `0912345678`, **cuando** se registra otro socio con la misma identificación, **entonces** la API rechaza con `MemberAlreadyRegistered`.
- **CA2.** **Dado** un socio eliminado de forma lógica con identificación `0912345678`, **cuando** se registra esa identificación, **entonces** se restaura el mismo registro y no se crea uno nuevo (S-36).
- **CA3.** **Dado** dos registros concurrentes con la misma identificación, **cuando** se procesan, **entonces** sólo uno se guarda, gracias al índice único sobre la identificación cifrada (sin filtro de `IsDeleted`).

### REQ-R13 · Datos del socio
**Fuente:** Reglas de negocio (lista de datos del socio) · **Roles:** Asesor · **Prioridad:** Must

El socio registra nombres, apellidos, identificación, fecha de nacimiento, correo, teléfono, dirección y el nombre y teléfono de un contacto de emergencia.

- **CA1.** **Dado** el formulario o el DTO de socio, **cuando** se omite cualquiera de esos campos, **entonces** la validación lo reporta como obligatorio y no se guarda.
- **CA2.** **Dado** un socio guardado, **cuando** se consulta por `GetForEdit`, **entonces** devuelve todos esos campos con los valores en claro (descifrados).
- **CA3.** **Dado** nombres o apellidos de más de 50 caracteres, o un correo de más de 120 o con formato inválido, **cuando** se guarda, **entonces** se rechaza.

### REQ-R14 · Datos del plan de membresía
**Fuente:** Reglas de negocio (datos del plan) · **Roles:** Administrador (mantiene), Asesor (consulta) · **Prioridad:** Must

Un plan tiene nombre, descripción, beneficios incluidos, duración en meses y precio.

- **CA1.** **Dado** un Admin, **cuando** crea el plan "Plan Trimestral" (descripción, 3 meses, precio 90.00, beneficios "Área de pesas" y "Clases grupales"), **entonces** se guarda el plan con sus 2 beneficios.
- **CA2.** **Dado** un nombre de plan duplicado, una duración fuera de 1..36 o un precio ≤ 0, **cuando** se guarda, **entonces** se rechaza (`PlanNameAlreadyExists` o `PlanDataInvalid`).
- **CA3.** **Dado** un Asesor, **cuando** consulta `Plan/GetLookup`, **entonces** obtiene los planes activos con duración, precio y beneficios (S-21).
- **CA4.** **Dado** un plan con membresías vigentes, **cuando** el Admin lo elimina, **entonces** la API rechaza con `PlanHasCurrentMemberships`.

---

## B — Backend (API REST)

### REQ-B01 · CRUD de usuarios por el Administrador
**Fuente:** Backend §1 ("El usuario administrador puede crear usuarios asesores y supervisores") · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** `administrador01`, **cuando** crea `supervisor02` con rol Supervisor y datos válidos, **entonces** el usuario queda `ACT`, activo, con `CreatorUserId` = Admin, y puede iniciar sesión.
- **CA2.** **Dado** un Admin, **cuando** consulta `UserAdministration/GetAll`, **entonces** ve todos los usuarios con rol, estado, creador, aprobador y si tienen sesión activa.
- **CA3.** **Dado** un Admin, **cuando** edita nombre, apellido, correo, identificación o rol de un asesor, **entonces** se guardan los cambios aplicando las mismas reglas que el alta.
- **CA4.** **Dado** un Admin, **cuando** elimina un usuario, **entonces** queda borrado de forma lógica, pierde sus sesiones y su asignación de punto (S-12), y su nombre de usuario no se puede reutilizar (S-13).
- **CA5.** **Dado** un Admin, **cuando** intenta eliminarse, cambiar su propio estado o quitarse su propio rol, **entonces** la API rechaza con `CannotModifyProtectedUser`.
- **CA6.** **Dado** que `administrador01` es el único usuario `ACT` con rol Admin, **cuando** cualquier operación (`Delete`, `ChangeStatus` a `INA`/`BLO`, `CreateOrEdit` que cambie su rol, o una importación) lo eliminaría, lo desactivaría o le quitaría el rol Admin, **entonces** la API rechaza con `LastAdministratorCannotBeRemoved` y no cambia nada (S-56).

### REQ-B02 · Alta de usuarios por el Supervisor con aprobación del Administrador
**Fuente:** Backend §1 ("el supervisor puede agregar usuarios asesores y supervisores, pero un usuario administrador debe aprobar") · **Roles:** Supervisor, Administrador · **Prioridad:** Must

- **CA1.** **Dado** `supervisor01`, **cuando** crea `asesor0003` con datos válidos, **entonces** el usuario queda `PEN`, inactivo, con `CreatorUserId` = supervisor01, y **no** puede iniciar sesión (`UserNotActive`).
- **CA2.** **Dado** un usuario `PEN`, **cuando** el Admin lo aprueba, **entonces** pasa a `ACT` con `ApproverUserId` = Admin y `ApprovalTime` = ahora, y ya puede iniciar sesión.
- **CA3.** **Dado** un usuario `PEN`, **cuando** el Admin lo rechaza con motivo, **entonces** pasa a `REC` con el motivo guardado, sigue sin poder iniciar sesión, y el Supervisor ve el rechazo en su bienvenida.
- **CA4.** **Dado** un usuario `ACT` o `REC`, **cuando** se intenta aprobar o rechazar, **entonces** la API rechaza con `UserNotPendingApproval`.
- **CA5.** **Dado** un Supervisor, **cuando** llama a `UserAdministration/Approve`, `Reject`, `ChangeStatus`, `Delete` o a `CreateOrEdit` con `Id`, **entonces** recibe error de autorización (S-09).
- **CA6.** **Dado** un Supervisor, **cuando** lista usuarios, **entonces** ve sólo los que él creó.

### REQ-B03 · Longitud del nombre de usuario
**Fuente:** Backend §1 ("mínimo 10 y máximo 24 caracteres") · **Roles:** Administrador, Supervisor · **Prioridad:** Must

- **CA1.** **Dado** el alta de un usuario, **cuando** el nombre es `asesor001` (9 caracteres), **entonces** se rechaza con `UserNameRulesMessage`.
- **CA2.** **Dado** el alta, **cuando** el nombre es `asesor0001` (10) o uno válido de 24 caracteres, **entonces** se acepta.
- **CA3.** **Dado** el alta, **cuando** el nombre tiene 25 caracteres (p. ej. `a` seguido de 24 dígitos), **entonces** se rechaza con `UserNameRulesMessage`.

### REQ-B04 · Formato del nombre de usuario
**Fuente:** Backend §1 ("iniciar con una letra y tener al menos 2 números; el único carácter especial permitido es el punto") · **Roles:** Administrador, Supervisor · **Prioridad:** Must

- **CA1.** **Dado** el alta, **cuando** el nombre es `1asesor.001` (empieza con dígito), **entonces** se rechaza con `UserNameRulesMessage`.
- **CA2.** **Dado** el alta, **cuando** el nombre es `asesor.uno1` (un solo dígito), **entonces** se rechaza.
- **CA3.** **Dado** el alta, **cuando** el nombre es `asesor_0001`, `asesor-0001`, `asesor 0001` o `asesoría001`, **entonces** se rechaza (S-15).
- **CA4.** **Dado** el alta, **cuando** el nombre es `asesor.0001`, **entonces** se acepta.
- **CA5.** **Dado** el formulario del front, **cuando** se escribe un nombre inválido, **entonces** el validador lo marca antes de enviar, con la misma regex que el backend (`user-validation.ts` ↔ `UserValidationRules.cs`).

### REQ-B05 · Nombre de usuario no duplicado
**Fuente:** Backend §1 ("no debe estar duplicado") · **Roles:** Administrador, Supervisor · **Prioridad:** Must

- **CA1.** **Dado** un usuario `asesor0001`, **cuando** se crea otro `asesor0001` (o `ASESOR0001`), **entonces** se rechaza con `UserNameAlreadyExists`.
- **CA2.** **Dado** un usuario `asesor0009` eliminado de forma lógica, **cuando** se crea `asesor0009`, **entonces** se rechaza con `UserNameAlreadyExists` (S-13).
- **CA3.** **Dado** un correo o una identificación ya usados por otro usuario (incluso eliminado), **cuando** se crea un usuario con ellos, **entonces** se rechaza con `EmailAlreadyExists` o `IdentificationAlreadyExists`.

### REQ-B06 · Reglas de la contraseña
**Fuente:** Backend §1 ("al menos una mayúscula, una minúscula, un número y un carácter especial, mínimo 10 y máximo 30") · **Roles:** Administrador, Supervisor, todos (cambio y recuperación) · **Prioridad:** Must

- **CA1.** **Dado** el alta, el cambio o la recuperación de contraseña, **cuando** la contraseña es `Gym.Prueba2026`, **entonces** se acepta.
- **CA2.** **Dado** lo mismo, **cuando** la contraseña es `gym.prueba2026` (sin mayúscula), `GYM.PRUEBA2026` (sin minúscula), `Gym.Prueba.` (sin número), `GymPrueba2026` (sin especial), `G.p1` (menos de 10), de 31 caracteres, o `Gym Prueba 2026!` (con espacios, S-15), **entonces** se rechaza con `PasswordRulesMessage`.
- **CA3.** **Dado** el formulario del front, **cuando** se escribe la contraseña, **entonces** `vm-password-requirements` muestra cada requisito cumplido o pendiente y el formulario no se envía hasta cumplirlos todos.

### REQ-B07 · Protección de contraseña, identificación y correo de usuarios
**Fuente:** Backend §1 ("deben estar protegidos (cifrados) en la base de datos") · **Roles:** — · **Prioridad:** Must

Contraseña con hash PBKDF2; correo e identificación con AES-256 determinístico y prefijo `enc:v1:` (ADR-002, S-16).

- **CA1.** **Dado** un usuario creado, **cuando** se consulta `Users` directamente en PostgreSQL, **entonces** `Password` es un hash de Identity (no reversible) y `EmailAddress`, `NormalizedEmailAddress` e `Identification` empiezan con `enc:v1:`.
- **CA2.** **Dado** el mismo usuario, **cuando** se consulta por la API, **entonces** el correo y la identificación se devuelven en claro.
- **CA3.** **Dado** los logs (`app-*.log`, `audit-*.json`) y la tabla `AuditLogs`, **cuando** se buscan la contraseña, el correo o la identificación en claro, **entonces** no aparecen.
- **CA4.** **Dado** un login con el correo, **cuando** se autentica, **entonces** funciona porque la búsqueda es por igualdad del valor cifrado normalizado. `UserLoginAttempts.UserNameOrEmailAddress` también se guarda cifrado.
- **CA5.** **Dado** las bases existentes con datos en claro, **cuando** corre `SensitiveDataEncryptionMigrator`, **entonces** los valores quedan cifrados una sola vez (es idempotente: no cifra dos veces).

### REQ-B08 · Estados del usuario y control de acceso
**Fuente:** *Derivado* de UI §Administrador ("Actualizar el estado") y de UI §Dashboard ("bloqueados") · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** usuarios en `PEN`, `REC`, `INA` o `BLO`, **cuando** intentan iniciar sesión con la contraseña correcta, **entonces** el login falla con `UserNotActive` y se registra un evento Warning de categoría Security.
- **CA2.** **Dado** un usuario `ACT`, **cuando** el Admin lo pasa a `INA` o `BLO`, **entonces** sus sesiones abiertas quedan revocadas (la siguiente llamada con su token responde 401) y se cierra su sesión de punto (S-12).
- **CA3.** **Dado** un usuario con 5 intentos fallidos seguidos, **cuando** intenta otra vez dentro de 900 s, **entonces** el login falla por bloqueo temporal (lockout), aunque la contraseña sea correcta.
- **CA4.** **Dado** un usuario bloqueado (lockout o `BLO`), **cuando** el Admin ejecuta `Unlock`, **entonces** puede iniciar sesión de nuevo y su estado es `ACT` (S-11).
- **CA5.** **Dado** una transición no permitida (p. ej. `REC → ACT` por `ChangeStatus`, o pasar un usuario a `PEN`), **cuando** se solicita, **entonces** la API rechaza con `InvalidUserStatusTransition` (S-10).

### REQ-B09 · CRUD de socios
**Fuente:** Backend §2 · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un Asesor, **cuando** crea, consulta (`GetAll` paginado, `GetForEdit`), edita y elimina un socio, **entonces** cada operación responde OK y el borrado es lógico.
- **CA2.** **Dado** un socio con membresía vigente, **cuando** el asesor lo elimina, **entonces** la API rechaza con `MemberHasCurrentMembership`.
- **CA3.** **Dado** un Administrador o un Supervisor, **cuando** llaman a cualquier método de `Member`, **entonces** reciben error de autorización (S-08).
- **CA4.** **Dado** el `GetAll` de socios, **cuando** se filtra por texto, **entonces** busca por nombres y apellidos (contiene), y por identificación sólo por igualdad exacta.

### REQ-B10 · Identificación del socio
**Fuente:** Backend §2 ("solo números, mínimo 10 y máximo 13 dígitos") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** el registro de un socio, **cuando** la identificación es `0912345678` (10) o `0912345678001` (13), **entonces** se acepta.
- **CA2.** **Dado** el registro, **cuando** la identificación es `091234567` (9), `09123456780012` (14), `09123A5678` o `0912-345678`, **entonces** se rechaza con `InvalidIdentification`.
- **CA3.** **Dado** un socio existente, **cuando** se intenta cambiar su identificación por `CreateOrEdit`, **entonces** el cambio se ignora o se rechaza (S-36).

### REQ-B11 · Edad mínima del socio
**Fuente:** Backend §2 ("al menos 16 años cumplidos a la fecha de inscripción") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** la fecha de negocio 2026-12-04, **cuando** se registra un socio nacido el 2010-12-04 (cumple 16 ese día), **entonces** se acepta.
- **CA2.** **Dado** la misma fecha, **cuando** el socio nació el 2010-12-05, **entonces** se rechaza con `MemberTooYoung`.
- **CA3.** **Dado** un socio ya registrado, **cuando** se edita su fecha de nacimiento a una que le daría menos de 16 años a su fecha de registro, **entonces** se rechaza (S-37).
- **CA4.** **Dado** la prueba unitaria con un `IBusinessClock` falso, **cuando** se fija "hoy", **entonces** el resultado no depende del reloj ni de la zona horaria del servidor.

### REQ-B12 · Dirección del socio
**Fuente:** Backend §2 ("al menos 15 caracteres y máximo 120") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** el registro, **cuando** la dirección tiene 14 caracteres después de `Trim()`, **entonces** se rechaza con `AddressLengthInvalid`.
- **CA2.** **Dado** el registro, **cuando** tiene 15 o 120 caracteres, **entonces** se acepta.
- **CA3.** **Dado** el registro, **cuando** tiene 121 caracteres, **entonces** se rechaza. La BD tiene de respaldo `varchar(120)` y el check `char_length >= 15`.

### REQ-B13 · Teléfonos del socio
**Fuente:** Backend §2 ("exactamente 10 dígitos y empezar con 09") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** el registro, **cuando** el teléfono y el de emergencia son `0987654321` y `0991234567`, **entonces** se aceptan.
- **CA2.** **Dado** el registro, **cuando** algún teléfono es `0887654321` (no empieza con 09), `098765432` (9 dígitos), `09876543210` (11) o `09876a4321`, **entonces** se rechaza con `InvalidMobilePhone`.

### REQ-B14 · Teléfono de emergencia distinto al del socio
**Fuente:** Backend §2 ("el teléfono de emergencia debe ser diferente al teléfono del socio") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** el registro o la edición, **cuando** el teléfono de emergencia es igual al del socio, **entonces** se rechaza con `EmergencyPhoneEqualsPhone`.
- **CA2.** **Dado** el formulario del front, **cuando** ambos teléfonos son iguales, **entonces** el validador `notEqualTo` marca el campo antes de enviar.

### REQ-B15 · CRUD de turnos
**Fuente:** Backend §3 · **Roles:** Supervisor (emite, reasigna, anula, consulta) · **Prioridad:** Must

- **CA1.** **Dado** un Supervisor, **cuando** emite (`Issue`), consulta (`GetAll`, `Get`, `GetTodayBoard`), reasigna (`Reassign`) y anula (`Annul`) turnos, **entonces** cada operación responde OK según las reglas de REQ-R06.
- **CA2.** **Dado** un turno anulado, **cuando** se consulta, **entonces** sigue visible como *Anulado*, con el motivo en su atención (S-48).
- **CA3.** **Dado** un Administrador o un Asesor, **cuando** llaman a `Ticket/Issue`, **entonces** reciben error de autorización.

### REQ-B16 · Formato del código de turno
**Fuente:** Backend §3 ("7 caracteres; 3 letras mayúsculas y 4 números") · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** cualquier turno emitido, **cuando** se lee su código, **entonces** cumple `^[A-Z]{3}[0-9]{4}$` y tiene exactamente 7 caracteres.
- **CA2.** **Dado** la tabla `Tickets`, **cuando** se intenta insertar un código que no cumple el patrón, **entonces** la BD lo rechaza (check de respaldo).
- **CA3.** **Dado** 9999 turnos `INS` emitidos en un día, **cuando** se emite el siguiente, **entonces** la API rechaza con `TicketSequenceExhausted` (S-30).

### REQ-B17 · Secuencia diaria del código de turno
**Fuente:** Backend §3 ("secuencia que se reinicia cada día") · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** el primer turno `INS` del 2026-12-04, **cuando** se emite, **entonces** su código es `INS0001`; el siguiente `INS` del día es `INS0002`.
- **CA2.** **Dado** turnos emitidos el 2026-12-04, **cuando** se emite el primer `INS` del 2026-12-05 (hora de Guayaquil), **entonces** su código es `INS0001`.
- **CA3.** **Dado** 50 emisiones concurrentes de tipo `INS` el mismo día, **cuando** terminan, **entonces** hay 50 códigos distintos `INS0001…INS0050`, sin duplicados ni saltos (prueba de integración, ADR-005).
- **CA4.** **Dado** una emisión cuya transacción falla después de pedir el código, **cuando** se revierte, **entonces** el número no se consume (el siguiente turno lo reutiliza).
- **CA5.** **Dado** el servidor en UTC y la hora 2026-12-05 03:30 UTC (22:30 del 2026-12-04 en Guayaquil), **cuando** se emite un turno, **entonces** su `BusinessDate` es 2026-12-04 (S-03).

### REQ-B18 · Prefijo del código según el tipo de atención
**Fuente:** Backend §3 ("INS0001 – Inscripción, PAG0001 – Pago de membresía") · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** turnos de tipo `INS`, `PAG`, `CPL`, `CFP` y `CAN`, **cuando** se emiten, **entonces** sus códigos empiezan con ese prefijo.
- **CA2.** **Dado** que ya existe `INS0003` hoy, **cuando** se emite el primer `PAG` del día, **entonces** su código es `PAG0001`: la secuencia es independiente por tipo.
- **CA3.** **Dado** `SELECT fn_ticket_next_code('INS', current_date)` sobre una BD limpia, **cuando** se ejecuta en psql, **entonces** devuelve `INS0001`.

### REQ-B19 · CRUD de membresías
**Fuente:** Backend §4 · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un Asesor, **cuando** inscribe (`Enroll`), consulta (`GetAll`, `Get`, `GetCurrentByMember`), cambia de plan, cambia la forma de pago y cancela, **entonces** cada operación responde OK según REQ-R10 y REQ-B20 a REQ-B22.
- **CA2.** **Dado** un socio, **cuando** se intenta dejarlo con dos membresías vigentes (p. ej. con dos inscripciones concurrentes), **entonces** la segunda falla. Lo garantiza el índice único parcial de vigentes (S-41).
- **CA3.** **Dado** un Admin o un Supervisor, **cuando** llaman a `Membership/Enroll`, **entonces** reciben error de autorización.

### REQ-B20 · Cambio de plan
**Fuente:** Backend §4 ("la membresía actual cambia de estado (REE), se crea un nuevo registro con estado de cambio de plan y se mantiene la fecha de fin") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** una membresía `ACT` del plan A con `EndDate` 2027-03-04, **cuando** el asesor cambia al plan B el 2026-12-04, **entonces** la membresía original pasa a `REE` y se crea una nueva `CPL` del plan B con `StartDate` 2026-12-04, `EndDate` 2027-03-04, la misma forma de pago y `PreviousMembershipId` apuntando a la original.
- **CA2.** **Dado** una membresía `CPL`, **cuando** se cambia de plan otra vez, **entonces** la `CPL` pasa a `REE` y se crea otra `CPL` con la misma `EndDate`.
- **CA3.** **Dado** el mismo plan, un plan inactivo o una membresía no vigente, **cuando** se solicita el cambio, **entonces** la API rechaza con `SamePlan`, `PlanInactive` o `MembershipNotCurrent`.
- **CA4.** **Dado** un fallo al crear la nueva membresía, **cuando** se revierte, **entonces** la original sigue `ACT`/`CPL` (atomicidad).

### REQ-B21 · Cancelación de la membresía
**Fuente:** Backend §4 ("se actualiza el estado y la fecha de fin") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** una membresía vigente con `EndDate` 2027-03-04, **cuando** el asesor la cancela el 2026-12-04, **entonces** queda `CAN`, con `EndDate` 2026-12-04, `CancellationDate` 2026-12-04 y el motivo (si se dio).
- **CA2.** **Dado** una membresía `CAN`, `REE` o `VEN`, **cuando** se intenta cancelar, **entonces** la API rechaza con `MembershipNotCurrent`.
- **CA3.** **Dado** una membresía cancelada, **cuando** el socio se inscribe de nuevo, **entonces** se permite porque ya no tiene vigente.

### REQ-B22 · Cambio de forma de pago con quién y cuándo
**Fuente:** Backend §4 ("se actualiza en la membresía vigente y se registra quién y cuándo realizó el cambio") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** una membresía vigente con "Efectivo", **cuando** `asesor0001` la cambia a "Tarjeta de crédito", **entonces** la membresía queda con la forma nueva y se guarda un registro en `MembershipPaymentMethodChanges` con la forma anterior, la nueva, `ChangedByUserId` = asesor0001 y `ChangeTime` = ahora.
- **CA2.** **Dado** la membresía, **cuando** se consulta `GetPaymentMethodChanges`, **entonces** se lista el historial con el nombre del usuario y la fecha y hora (en hora de Guayaquil en la UI).
- **CA3.** **Dado** la misma forma de pago o una membresía no vigente, **cuando** se solicita el cambio, **entonces** la API rechaza con `SamePaymentMethod` o `MembershipNotCurrent`.

### REQ-B23 · CRUD de las demás tablas del esquema
**Fuente:** *Derivado* de Entrega ("archivo de Postman con los CRUD de cada tabla") · **Roles:** según la matriz de permisos · **Prioridad:** Must

`rol`, `userstatus`, `frontdesk`, `userdesk`, `attentiontype`, `attentionstatus`, `attention`, `payment`, `membershipstatus`, `methodpayment`, `plan` y `benefit` tienen endpoints de alta, consulta, edición y baja (o su equivalente de negocio, S-48), expuestos como AppServices.

- **CA1.** **Dado** el rol con permiso, **cuando** ejecuta Create, GetAll, GetForEdit, Update y Delete de cada catálogo, **entonces** cada operación responde OK y el borrado es lógico.
- **CA2.** **Dado** un registro de catálogo de sistema, **cuando** se elimina o se cambia su código, **entonces** se rechaza con `SystemCatalogItemCannotBeDeleted` (S-50).
- **CA3.** **Dado** la colección Postman, **cuando** se ejecuta con newman, **entonces** hay una carpeta por tabla y todas sus pruebas pasan.

### REQ-B24 · Recuperación de contraseña (API)
**Fuente:** *Derivado* de UI §Login ("permitir recuperar la contraseña") · **Roles:** anónimo · **Prioridad:** Must

- **CA1.** **Dado** un usuario `ACT` con correo registrado, **cuando** se llama a `Account/SendPasswordResetCode` con ese correo, **entonces** responde OK y llega a Mailpit un correo con un enlace `…/account/reset-password?userId=…&resetCode=…`.
- **CA2.** **Dado** un correo no registrado o de un usuario no `ACT`, **cuando** se llama al mismo método, **entonces** responde OK igual, sin enviar correo ni revelar si existe (S-18).
- **CA3.** **Dado** un código válido emitido hace menos de 30 min, **cuando** se llama a `Account/ResetPassword` con una contraseña válida, **entonces** se cambia la contraseña, se invalida el código y se revocan las sesiones abiertas del usuario.
- **CA4.** **Dado** un código vencido (más de 30 min), ya usado o incorrecto, **cuando** se usa, **entonces** la API rechaza con `InvalidPasswordResetCode`.
- **CA5.** **Dado** una contraseña nueva que no cumple REQ-B06, **cuando** se restablece, **entonces** se rechaza con `PasswordRulesMessage`.

### REQ-B25 · Autenticación, sesiones revocables y logout
**Fuente:** *Derivado* de REQ-N05 y de UI §Dashboard ("sesión activa o inactiva") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** credenciales válidas de un usuario `ACT`, **cuando** llama a `TokenAuth/Authenticate`, **entonces** recibe un token y se crea un `UserSession` con el `jti`, la hora de emisión y la de expiración.
- **CA2.** **Dado** un token válido, **cuando** llama a `TokenAuth/Logout`, **entonces** el `UserSession` queda con `LogoutTime`, se cierra su sesión de punto si la tiene, y la siguiente llamada con ese token responde 401.
- **CA3.** **Dado** un `UserSession` revocado por el Admin (`UserSession/Revoke`), **cuando** se usa el token, **entonces** responde 401 y se registra un Warning de categoría Security.
- **CA4.** **Dado** un token expirado (`Authentication:JwtBearer:ExpirationMinutes`), **cuando** se usa, **entonces** responde 401.

### REQ-B26 · Menú por rol desde la base de datos (API)
**Fuente:** *Derivado* de UI ("el menú debe cargarse desde la base de datos de acuerdo al rol") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** cada rol, **cuando** su usuario llama a `Menu/GetMyMenu`, **entonces** recibe el árbol de menú asignado a su rol en `RoleMenus` (con los ancestros de cada ítem), ordenado y con los textos localizados. La consulta la resuelve `fn_menu_by_user`.
- **CA2.** **Dado** los tres roles, **cuando** se comparan sus menús, **entonces** son distintos según la semilla de `docs/arquitectura/modelo-dominio.md` §7.6:
  - **Admin:** Bienvenida, Dashboard, Seguridad (Usuarios, Roles), Puntos de atención, Planes y Catálogos.
  - **Supervisor:** Bienvenida, Usuarios, Asignación de asesores y Turnos.
  - **Asesor:** Bienvenida, Atención al socio y Socios.
- **CA3.** **Dado** un cambio en el seed `MenuCreator`, **cuando** corre el Migrator, **entonces** el siguiente `GetMyMenu` refleja el cambio (los ítems retirados se dan de baja). No hay mantenimiento de menús desde la aplicación.
- **CA4.** **Dado** un ítem con `PermissionName` que el usuario no tiene, **cuando** se arma el menú, **entonces** no se muestra aunque esté asignado al rol.

### REQ-B27 · Carga masiva (API)
**Fuente:** *Derivado* de UI §Administrador y §Socios ("carga masiva … desde un archivo .xlsx o .csv") · **Roles:** Administrador y Supervisor (usuarios), Asesor (socios) · **Prioridad:** Must

- **CA1.** **Dado** un archivo `.xlsx` o `.csv` con 10 filas válidas y 3 inválidas, **cuando** se sube a `api/import/users` o `api/import/members`, **entonces** la respuesta es `{ total: 13, succeeded: 10, failed: 3, errors: [{row, field, message}…] }` y las 10 filas válidas quedan guardadas.
- **CA2.** **Dado** un archivo de más de 5 MB, con más de 1000 filas o con otra extensión, **cuando** se sube, **entonces** se rechaza antes de procesar con `ImportFileTooLarge`, `ImportTooManyRows` o `ImportInvalidExtension`.
- **CA3.** **Dado** filas duplicadas dentro del mismo archivo (mismo usuario o misma identificación), **cuando** se procesa, **entonces** la segunda aparición se reporta como error.
- **CA4.** **Dado** usuarios importados por un Supervisor, **cuando** termina la carga, **entonces** quedan `PEN`. Si los importa el Admin, quedan `ACT`. Las filas sin contraseña reciben una generada y un correo de restablecimiento.
- **CA5.** **Dado** `GET api/import/{users|members}/template?format=xlsx|csv`, **cuando** se descarga, **entonces** el archivo trae los encabezados y una fila de ejemplo.

### REQ-B28 · Flujo de atención de un turno (API)
**Fuente:** *Derivado* de REQ-R07, REQ-R09 y UI §Atención · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un turno tomado (`ATE`), **cuando** el asesor identifica al socio (`IdentifyMember`), **entonces** la atención queda con `MemberId`.
- **CA2.** **Dado** una atención `ATE` con socio, **cuando** el asesor la finaliza (`Complete`), **entonces** queda `FIN` con `EndTime`. Sin socio, la API rechaza con `MemberRequiredToComplete` (S-33).
- **CA3.** **Dado** un turno cuya atención el asesor ya finalizó con el socio identificado, y sin otras atenciones `PEN` ni `ATE`, **cuando** el asesor agrega un proceso `PAG` (`AddProcess`), **entonces** se crea otra atención `ATE` del mismo turno y socio. Si no se cumple, la API rechaza con `AttentionProcessNotAllowed`. El front llama `Complete` y después `AddProcess`, para respetar "un asesor con una sola atención `ATE`" (ajuste de F2-01).
- **CA4.** **Dado** un turno cuyo socio no se presentó, **cuando** el asesor anula la atención con motivo, **entonces** queda `ANU` y, si todas están `ANU`, el turno se ve como *Anulado*.
- **CA5.** **Dado** una atención `FIN` o `ANU`, **cuando** se intenta finalizar o anular otra vez, **entonces** la API rechaza con `AttentionNotInProgress`.

### REQ-B29 · Sesión de punto de atención (API)
**Fuente:** *Derivado* de REQ-R04 · **Roles:** Asesor (propia), Supervisor (forzar cierre) · **Prioridad:** Must

- **CA1.** **Dado** un asesor asignado a P1 y P1 libre, **cuando** llama a `DeskSession/Open`, **entonces** se abre una sesión en P1 con `StartTime` y `LastHeartbeatTime` = ahora.
- **CA2.** **Dado** una sesión abierta, **cuando** llega un `Heartbeat`, **entonces** se actualiza `LastHeartbeatTime`. Si la sesión ya fue cerrada (forzada o abandonada), responde `DeskSessionClosed` y la UI lo informa.
- **CA3.** **Dado** un asesor no asignado a ningún punto, **cuando** llama a `Open`, **entonces** la API rechaza con `AdvisorNotAssignedToDesk`.
- **CA4.** **Dado** una sesión abierta, **cuando** el Supervisor ejecuta `ForceClose`, **entonces** la sesión se cierra con motivo "forzada" y se registra un Warning de categoría Security.
- **CA5.** **Dado** sesiones sin heartbeat hace más de 15 min, **cuando** corre el worker periódico (`sp_close_stale_desk_sessions`), **entonces** se cierran con motivo "abandonada".

---

## N — Notas técnicas obligatorias del backend

### REQ-N01 · Diseño orientado a dominios (DDD)
**Fuente:** Backend · Nota ("Usar patrón DDD u Onion") · **Prioridad:** Must

- **CA1.** **Dado** el código de `Core/App/**`, **cuando** se revisa, **entonces** las entidades tienen setters privados, factories y métodos de negocio. Las reglas están en entidades, value objects o managers (`*Manager : DomainService`), no en AppServices ni en controllers (ADR-001).
- **CA2.** **Dado** el proyecto Core, **cuando** se revisan sus referencias, **entonces** no depende de EF Core, Npgsql ni ASP.NET.
- **CA3.** **Dado** cada regla de negocio de este documento, **cuando** se buscan sus pruebas, **entonces** hay al menos una prueba unitaria de dominio por regla.

### REQ-N02 · Eliminaciones lógicas
**Fuente:** Backend · Nota · **Prioridad:** Must

- **CA1.** **Dado** cualquier entidad de negocio, **cuando** se elimina por la API, **entonces** la fila sigue en la BD con `IsDeleted = true`, `DeleterUserId` y `DeletionTime`.
- **CA2.** **Dado** registros eliminados, **cuando** se consultan los listados, **entonces** no aparecen (filtro global de ABP).
- **CA3.** **Dado** los índices únicos de negocio, **cuando** se revisan, **entonces** filtran `"IsDeleted" = false` donde corresponde, salvo la identificación del socio y del usuario y el nombre de usuario, que son únicos también entre los borrados.

### REQ-N03 · Swagger
**Fuente:** Backend · Nota · **Prioridad:** Must

- **CA1.** **Dado** la API arriba, **cuando** se abre `/swagger`, **entonces** se listan todos los AppServices y controllers, agrupados por módulo.
- **CA2.** **Dado** Swagger, **cuando** se pega un token en "Authorize" (bearer), **entonces** las llamadas protegidas funcionan desde la UI de Swagger.

### REQ-N04 · Entity Framework Core
**Fuente:** Backend · Nota ("Usar Entity Framework o Dapper") · **Prioridad:** Must

- **CA1.** **Dado** el acceso a datos, **cuando** se revisa, **entonces** se usa EF Core 8 (Npgsql) con `IRepository<T>`, configuración por `IEntityTypeConfiguration` y migraciones versionadas.
- **CA2.** **Dado** una entidad nueva, **cuando** se agrega, **entonces** tiene `DbSet`, configuración y migración. Las migraciones ya aplicadas no se editan.

### REQ-N05 · JWT con claims cifrados
**Fuente:** Backend · Nota ("Implementar JWT con claims encriptadas (Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** un login exitoso, **cuando** se inspecciona `accessToken`, **entonces** es un JWE compacto de **5 partes** (`header.encryptedKey.iv.ciphertext.tag`) con `alg = A256KW` y `enc = A256CBC-HS512`.
- **CA2.** **Dado** el token, **cuando** se pega en jwt.io, **entonces** no se pueden leer sus claims.
- **CA3.** **Dado** un token con la firma o el cifrado alterados, **cuando** se usa, **entonces** responde 401.
- **CA4.** **Dado** las claves `Authentication__JwtBearer__SecurityKey` y `Authentication__JwtBearer__EncryptionKey`, **cuando** se revisan los `appsettings*.json` versionados, **entonces** no contienen valores reales (ADR-003).

### REQ-N06 · Al menos un stored procedure o función
**Fuente:** Backend · Nota ("Usar Stored Procedures o Funciones (Al menos 1)") · **Prioridad:** Must

- **CA1.** **Dado** la BD migrada, **cuando** se ejecuta `\df fn_*` en psql, **entonces** aparecen `fn_ticket_next_code`, `fn_menu_by_user`, `fn_welcome_summary`, `fn_dashboard_user_indicators`, `fn_dashboard_desk_indicators` y `fn_dashboard_staff_indicators`. `\df sp_*` muestra `sp_close_stale_desk_sessions`.
- **CA2.** **Dado** la API, **cuando** se emite un turno, se pide el menú o se abre la bienvenida, **entonces** la operación usa la función correspondiente vía `IStoredProcedureExecutor` (con `SELECT`, nunca `CommandType.StoredProcedure`; ADR-004).

---

## UI — Interfaces

### REQ-UI01 · Login y acceso a la página principal
**Fuente:** Frontend ("realizar un login y posteriormente entrar al dashboard o página principal") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** credenciales válidas, **cuando** el usuario inicia sesión, **entonces** entra a la página de **Bienvenida** con el sidebar y el menú de su rol.
- **CA2.** **Dado** credenciales inválidas o un usuario no `ACT`, **cuando** intenta entrar, **entonces** ve un mensaje de error claro y sigue en el login.
- **CA3.** **Dado** un usuario autenticado, **cuando** abre `/account/login`, **entonces** se lo redirige a la app (`anonymousOnlyGuard`).
- **CA4.** **Dado** el login, **cuando** se revisa, **entonces** no hay opción de auto-registro.

### REQ-UI02 · Recuperar la contraseña
**Fuente:** Frontend · Login ("permitir recuperar la contraseña") · **Roles:** anónimo · **Prioridad:** Must

- **CA1.** **Dado** la pantalla de login, **cuando** el usuario pulsa "¿Olvidaste tu contraseña?", **entonces** va a `forgot-password`, ingresa su correo y ve un mensaje neutro ("si el correo existe, recibirás un enlace").
- **CA2.** **Dado** el enlace del correo, **cuando** se abre, **entonces** `reset-password` pide la contraseña nueva y su confirmación, con la lista de requisitos. Al guardar, informa el éxito y lleva al login.
- **CA3.** **Dado** un enlace vencido, **cuando** se envía el formulario, **entonces** se muestra el error `InvalidPasswordResetCode`.

### REQ-UI03 · Validar que los datos se ingresen antes de consumir el servicio
**Fuente:** Frontend · Login ("validar que los datos sean ingresados antes de consumir el servicio") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** el login con usuario o contraseña vacíos, **cuando** se pulsa "Ingresar", **entonces** no sale ninguna petición HTTP (verificable en la pestaña Network o en una prueba unitaria con `HttpTestingController`) y los campos se marcan como obligatorios.
- **CA2.** **Dado** cualquier formulario de la app (usuarios, socios, turnos, planes), **cuando** es inválido, **entonces** el botón de guardar no envía la petición.

### REQ-UI04 · Validar datos de entrada
**Fuente:** Frontend · Login ("validar datos de entrada") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** el login, **cuando** el usuario escribe más caracteres que el máximo permitido, **entonces** el campo lo limita o lo marca.
- **CA2.** **Dado** los formularios de usuario y socio, **cuando** se ingresan datos inválidos (nombre de usuario, contraseña, identificación, celular, edad, dirección, teléfono de emergencia igual), **entonces** los validadores del design system (`username`, `password`, `identification`, `mobilePhone`, `minAge`, `notEqualTo`, `matchField`) muestran el mensaje localizado junto al campo.
- **CA3.** **Dado** los validadores del front, **cuando** se ejecutan sus pruebas (`npm run test:ci`), **entonces** cubren los mismos casos válidos e inválidos que los REQ-B03 a B06 y B10 a B14.

### REQ-UI05 · Bienvenida con los datos del usuario
**Fuente:** Frontend · Bienvenida ("TODOS LOS USUARIOS") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** cualquier rol, **cuando** entra a la Bienvenida, **entonces** ve su nombre completo, usuario, correo, rol, estado y último acceso.
- **CA2.** **Dado** un Asesor, **cuando** entra, **entonces** ve además su punto asignado, o "sin punto asignado" (S-54).

### REQ-UI06 · Turnos atendidos en el día según el rol
**Fuente:** Frontend · Bienvenida ("SUPERVISOR: los que asignó a sus asesores; ADMINISTRADOR: el total general") · **Roles:** Administrador, Supervisor, Asesor · **Prioridad:** Must

- **CA1.** **Dado** hoy hay 5 turnos atendidos: 3 emitidos por `supervisor01` y 2 por `supervisor02`, **cuando** entra el Admin, **entonces** ve **5**.
- **CA2.** **Dado** el mismo escenario, **cuando** entra `supervisor01`, **entonces** ve **3**.
- **CA3.** **Dado** que `asesor0001` finalizó atenciones de 2 turnos hoy, **cuando** entra, **entonces** ve **2** (S-34).
- **CA4.** **Dado** turnos atendidos ayer, **cuando** se consulta hoy, **entonces** no se cuentan (fecha de negocio de Guayaquil).

### REQ-UI07 · Usuarios pendientes de aprobación del Supervisor
**Fuente:** Frontend · Bienvenida ("para el usuario supervisor, mostrar los usuarios creados pendientes de aprobación") · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** que `supervisor01` creó 2 usuarios `PEN` y 1 `ACT`, **cuando** entra a la Bienvenida, **entonces** ve una lista con los 2 pendientes (usuario, nombre, rol, fecha de creación).
- **CA2.** **Dado** que el Admin aprueba uno, **cuando** el Supervisor recarga, **entonces** ese usuario ya no aparece como pendiente.
- **CA3.** **Dado** usuarios `PEN` creados por otro supervisor, **cuando** entra `supervisor01`, **entonces** no los ve.

### REQ-UI08 · Dashboard sólo para el Administrador
**Fuente:** Frontend · Dashboard ("SOLO PARA ADMINISTRADOR") · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** un Admin, **cuando** abre el menú, **entonces** ve "Dashboard" y puede entrar.
- **CA2.** **Dado** un Supervisor o un Asesor, **cuando** navega a `/app/dashboard` por URL, **entonces** el guard lo redirige y la API `Dashboard/*` responde 403.

### REQ-UI09 · Indicadores de usuarios
**Fuente:** Frontend · Dashboard ("con sesión activa o inactiva, bloqueados, etc.") · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** el dashboard, **cuando** carga, **entonces** muestra KPIs de total de usuarios, con sesión activa, sin sesión, activos, inactivos, pendientes, rechazados y bloqueados (lockout y `BLO`) (S-11, S-52).
- **CA2.** **Dado** el dashboard, **cuando** se ve el desglose, **entonces** los indicadores se muestran también por rol (Supervisor y Asesor).
- **CA3.** **Dado** que un usuario cierra sesión, **cuando** se refresca el dashboard, **entonces** pasa de "con sesión" a "sin sesión".

### REQ-UI10 · Indicadores de puntos, asesores y supervisores con filtro de fechas
**Fuente:** Frontend · Dashboard ("indicadores de puntos de atención, asesores y supervisores, con filtros por fecha") · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** un rango Desde/Hasta, **cuando** se aplica, **entonces** se ven, por punto: turnos emitidos, atendidos, anulados y pendientes, tiempos promedio de espera y de atención, asesores asignados y si tiene sesión abierta; con gráfico por punto.
- **CA2.** **Dado** el mismo rango, **cuando** se aplica, **entonces** la tabla de asesores muestra por cada uno atenciones finalizadas y anuladas y tiempo promedio. La de supervisores muestra turnos emitidos, usuarios creados y pendientes.
- **CA3.** **Dado** `Desde > Hasta` o un rango de más de 366 días, **cuando** se aplica, **entonces** se muestra el error `DateRangeInvalid` y no se consulta (S-53).
- **CA4.** **Dado** el dashboard sin filtro, **cuando** carga, **entonces** usa el día de hoy.

### REQ-UI11 · Administración de usuarios: actualizar campos
**Fuente:** Frontend · Usuario Administrador ("actualizar los campos de los usuarios asesores y supervisores; deberá considerar qué campos son necesarios") · **Roles:** Administrador · **Prioridad:** Must

Campos editables: nombre, apellido, correo, identificación y rol (Supervisor/Asesor). El nombre de usuario sólo es editable si cumple las reglas y no se duplica. La contraseña no se edita aquí: se restablece con su propia acción.

- **CA1.** **Dado** el grid de usuarios, **cuando** el Admin edita un asesor, **entonces** el modal precarga los datos, valida con las reglas de REQ-B03 a B06 y guarda con un mensaje de éxito.
- **CA2.** **Dado** el grid, **cuando** se filtra por texto, estado o rol, y se pagina u ordena, **entonces** los resultados vienen del servidor (`vm-data-grid`).
- **CA3.** **Dado** un error de negocio (p. ej. correo duplicado), **cuando** se guarda, **entonces** se muestra el mensaje y el modal sigue abierto.

### REQ-UI12 · Administración de usuarios: actualizar estado
**Fuente:** Frontend · Usuario Administrador ("actualizar el estado") · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** un usuario `ACT`, **cuando** el Admin lo inactiva o lo bloquea (con confirmación), **entonces** el badge de estado cambia y se muestra un mensaje de éxito.
- **CA2.** **Dado** usuarios `PEN`, **cuando** el Admin los aprueba o los rechaza con motivo, **entonces** cambian a `ACT` o `REC`.
- **CA3.** **Dado** un usuario bloqueado, **cuando** el Admin pulsa "Desbloquear", **entonces** vuelve a `ACT` y se limpia el lockout.

### REQ-UI13 · Carga masiva de usuarios
**Fuente:** Frontend · Usuario Administrador ("carga masiva de usuarios supervisores y asesores desde un archivo .xlsx o .csv") · **Roles:** Administrador (y Supervisor, S-55) · **Prioridad:** Must

- **CA1.** **Dado** el modal de importación, **cuando** el usuario descarga la plantilla, **entonces** obtiene un `.xlsx` o `.csv` con los encabezados correctos.
- **CA2.** **Dado** un archivo con filas buenas y malas, **cuando** se sube, **entonces** se muestra el resultado (total, exitosos, fallidos y una tabla de errores por fila y campo) y el grid se refresca.
- **CA3.** **Dado** un archivo de más de 5 MB o con otra extensión, **cuando** se selecciona, **entonces** `vm-file-upload` lo rechaza antes de subirlo.

### REQ-UI14 · Interfaz de asignación de turnos del Supervisor
**Fuente:** Frontend ("Interfaz de asignación de turnos del usuario supervisor") · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** la pantalla de Turnos, **cuando** el Supervisor elige el tipo de atención y el punto y pulsa "Emitir", **entonces** se muestra destacado el código generado (p. ej. `INS0004`) y el turno aparece en el tablero del día.
- **CA2.** **Dado** el tablero del día, **cuando** se filtra por punto o estado, **entonces** se ven los turnos con código, tipo, punto, hora, estado derivado y asesor.
- **CA3.** **Dado** un turno pendiente, **cuando** el Supervisor lo reasigna o lo anula (con confirmación y motivo), **entonces** el tablero se actualiza.

### REQ-UI15 · Interfaz de procesos de atención al socio
**Fuente:** Frontend ("Interfaz para procesos de atención al socio (SOLO PARA ASESOR)") · **Roles:** Asesor · **Prioridad:** Must

Flujo por pasos: abrir sesión en el punto → cola → tomar turno → buscar o registrar socio → panel del proceso (INS, PAG, CPL, CFP, CAN) con "agregar otro proceso" → finalizar o "no se presentó".

- **CA1.** **Dado** un asesor sin sesión, **cuando** entra a "Atención al socio", **entonces** se le pide abrir sesión en su punto. Si el punto está ocupado, se informa quién lo ocupa.
- **CA2.** **Dado** una sesión abierta, **cuando** toma un turno de la cola, **entonces** pasa al paso de identificación: busca por identificación y, si no existe, registra al socio.
- **CA3.** **Dado** un socio identificado, **cuando** ejecuta el proceso del turno (inscripción, pago, cambio de plan, cambio de forma de pago o cancelación), **entonces** se muestra el resultado y la opción de agregar otro proceso o finalizar.
- **CA4.** **Dado** la sesión abierta, **cuando** pasan 60 s, **entonces** el front envía un heartbeat. Si la sesión fue cerrada por otro, la UI lo informa y vuelve al paso 1.
- **CA5.** **Dado** un Admin o un Supervisor, **cuando** navegan a la ruta de atención, **entonces** el guard los redirige.

### REQ-UI16 · Mantenimiento de socios: actualizar campos
**Fuente:** Frontend · Socios ("actualizar los campos del socio; deberá considerar qué campos son necesarios") · **Roles:** Asesor · **Prioridad:** Must

Campos editables: nombres, apellidos, fecha de nacimiento, correo, teléfono, dirección y contacto de emergencia. La identificación es de sólo lectura (S-36).

- **CA1.** **Dado** el grid de socios, **cuando** el asesor edita un socio, **entonces** el formulario valida con REQ-B10 a B14 y guarda con un mensaje de éxito.
- **CA2.** **Dado** un socio, **cuando** se abre su historial, **entonces** se ven sus membresías, pagos, cambios de forma de pago y atenciones.

### REQ-UI17 · Mantenimiento de socios: actualizar estado
**Fuente:** Frontend · Socios ("actualizar el estado") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** un socio activo, **cuando** el asesor lo inactiva (con confirmación), **entonces** el badge cambia a "Inactivo" y ya no se lo puede inscribir ni cambiar de plan (S-35).
- **CA2.** **Dado** un socio inactivo, **cuando** se reactiva, **entonces** vuelve a "Activo".

### REQ-UI18 · Carga masiva de socios
**Fuente:** Frontend · Socios ("carga masiva de socios desde un archivo .xlsx o .csv") · **Roles:** Asesor · **Prioridad:** Must

- **CA1.** **Dado** el modal de importación de socios, **cuando** se sube un archivo con filas buenas y malas (menor de 16, identificación duplicada, teléfono inválido), **entonces** se importan las buenas y se listan los errores por fila.
- **CA2.** **Dado** la plantilla, **cuando** se abre en Excel, **entonces** la identificación y los teléfonos son columnas de texto, para conservar los ceros a la izquierda.

### REQ-UI19 · Menú cargado desde la base de datos según el rol
**Fuente:** Frontend ("EL MENÚ DEBE CARGARSE DESDE LA BASE DE DATOS DE ACUERDO AL ROL") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** un login, **cuando** se arma el sidebar, **entonces** los ítems vienen de `Menu/GetMyMenu` (no de un arreglo fijo en el front).
- **CA2.** **Dado** el Admin cambia los ítems de un rol, **cuando** un usuario de ese rol vuelve a iniciar sesión, **entonces** ve el menú nuevo.
- **CA3.** **Dado** la ruta activa, **cuando** se navega, **entonces** el título del header sale del ítem de menú activo.

### REQ-UI20 · Menú en navbar o sidebar
**Fuente:** Frontend ("el diseño debe estar en un navbar o en un sidebar") · **Roles:** todos · **Prioridad:** Must

- **CA1.** **Dado** la app autenticada, **cuando** se muestra, **entonces** el menú está en el sidebar de Metronic demo27, con íconos Keenicons y submenús por módulo.
- **CA2.** **Dado** una pantalla angosta, **cuando** se abre el sidebar, **entonces** funciona como drawer.

### REQ-UI21 · Asignación de asesores a puntos (Supervisor)
**Fuente:** *Derivado* de REQ-R05 · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** el tablero de puntos, **cuando** carga, **entonces** cada punto muestra sus asesores (máx. 2), su estado, si hay sesión abierta y quién la tiene.
- **CA2.** **Dado** un punto con cupo, **cuando** el Supervisor asigna un asesor disponible, **entonces** el tablero se actualiza. Con 2 asesores, el botón "Asignar" se deshabilita.
- **CA3.** **Dado** una sesión abierta, **cuando** el Supervisor la fuerza a cerrar (con confirmación), **entonces** el punto queda libre.

### REQ-UI22 · Alta de usuarios por el Supervisor
**Fuente:** *Derivado* de REQ-B02 · **Roles:** Supervisor · **Prioridad:** Must

- **CA1.** **Dado** un Supervisor en la pantalla de Usuarios, **cuando** crea un usuario, **entonces** se le informa que queda pendiente de aprobación y aparece con badge "Pendiente".
- **CA2.** **Dado** el grid del Supervisor, **cuando** carga, **entonces** sólo muestra sus usuarios y no ofrece las acciones editar, eliminar, cambiar estado ni aprobar.

### REQ-UI23 · Mantenimiento de puntos de atención
**Fuente:** *Derivado* de REQ-R03 y REQ-B23 (`frontdesk`) · **Roles:** Administrador · **Prioridad:** Must

- **CA1.** **Dado** el Admin, **cuando** crea, edita, activa o inactiva y elimina puntos, **entonces** cada acción se refleja en el grid con un mensaje.
- **CA2.** **Dado** un punto con sesión abierta o turnos pendientes, **cuando** se lo inactiva o elimina, **entonces** se muestra el error `DeskInUse` (S-25).

### REQ-UI24 · Mantenimiento de planes, beneficios y catálogos
**Fuente:** *Derivado* de REQ-R14 y REQ-B23 · **Roles:** Administrador · **Prioridad:** Should

- **CA1.** **Dado** el Admin, **cuando** crea o edita un plan, **entonces** gestiona sus beneficios en el mismo formulario (agregar y quitar).
- **CA2.** **Dado** las pantallas de catálogo (estados de usuario, tipos y estados de atención, estados de membresía, formas de pago), **cuando** se editan, **entonces** los registros de sistema muestran el código bloqueado y no se pueden eliminar.

---

## C — Consideraciones de frontend

### REQ-C01 · Desarrollo modularizado
**Fuente:** Frontend · Consideraciones ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** `frontend/src/app/modules/`, **cuando** se revisa, **entonces** existe una carpeta por módulo (`dashboard`, `security`, `attention`, `members`, `memberships`, `catalogs`), cada una con su archivo `*.routes.ts` y sus componentes standalone. La Bienvenida vive en `dashboard/welcome`, sin permiso de ruta.
- **CA2.** **Dado** el build de producción, **cuando** se inspeccionan los bundles, **entonces** cada módulo genera su propio chunk lazy.

### REQ-C02 · Las rutas llaman a los módulos
**Fuente:** Frontend · Consideraciones ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** `app-routing.module.ts`, **cuando** se revisa, **entonces** cada módulo se carga con `loadChildren: () => import('./modules/x/x.routes')`.
- **CA2.** **Dado** la app, **cuando** se navega por primera vez a un módulo, **entonces** el chunk se descarga en ese momento (visible en Network).

### REQ-C03 · Protección de rutas
**Fuente:** Frontend · Consideraciones ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** un usuario no autenticado, **cuando** abre cualquier ruta `/app/**`, **entonces** se lo redirige al login.
- **CA2.** **Dado** un usuario autenticado sin el permiso de la ruta (`data.permission`), **cuando** la abre por URL, **entonces** `permissionGuard` (canMatch + canActivate) lo redirige a la Bienvenida y no se carga el chunk.
- **CA3.** **Dado** las pruebas del guard, **cuando** se ejecuta `npm run test:ci`, **entonces** cubren los casos con permiso, sin permiso y sin sesión.

### REQ-C04 · Interceptor de peticiones
**Fuente:** Frontend · Consideraciones ("adjuntar el JWT, cabeceras y demás datos necesarios (Opcional)") · **Prioridad:** Could (se implementa)

- **CA1.** **Dado** cualquier petición al API, **cuando** sale, **entonces** lleva `Authorization: Bearer <JWE>`, `X-Correlation-Id`, `X-Client-App` y `Accept-Language: es-EC`.
- **CA2.** **Dado** una respuesta 401, **cuando** llega, **entonces** el interceptor de errores de autenticación limpia la sesión y redirige al login con un mensaje.
- **CA3.** **Dado** la app, **cuando** se revisa, **entonces** `HttpClient` se provee una sola vez (`provideHttpClient(withInterceptorsFromDi())`), sin `HttpClientModule` duplicado en los módulos lazy.

### REQ-C05 · Mensajes de error y de éxito
**Fuente:** Frontend · Consideraciones · **Prioridad:** Must

- **CA1.** **Dado** cualquier guardado exitoso, **cuando** termina, **entonces** se muestra un toast de éxito localizado.
- **CA2.** **Dado** un error de negocio o de red, **cuando** llega, **entonces** se muestra el mensaje localizado del backend, o uno genérico si no lo hay.
- **CA3.** **Dado** una acción destructiva (eliminar, anular, cancelar, forzar cierre), **cuando** se pulsa, **entonces** se pide confirmación (`VmConfirmService`).

### REQ-C06 · Indicador de procesamiento (loading)
**Fuente:** Frontend · Consideraciones · **Prioridad:** Must

- **CA1.** **Dado** cualquier petición HTTP en curso, **cuando** está pendiente, **entonces** se ve `vm-loading-bar` arriba (alimentado por `LoadingInterceptor`).
- **CA2.** **Dado** un botón de guardar, **cuando** se pulsa, **entonces** queda deshabilitado con spinner (`vmBusy`) hasta la respuesta, para evitar el doble envío.
- **CA3.** **Dado** un grid cargando, **cuando** espera datos, **entonces** muestra su estado de carga. Sin datos muestra el estado vacío y con error, el estado de error.

### REQ-C07 · Plantilla de diseño
**Fuente:** Frontend · Consideraciones ("utilizar plantillas de diseño – el de su elección") · **Prioridad:** Must

- **CA1.** **Dado** la app, **cuando** se revisa, **entonces** usa Metronic 8 demo27 sobre Bootstrap 5, con la paleta del proyecto (`#1F5FD1`, `#0F1623`, `#5EEAD4`, Inter) y sin clases de AdminLTE ni BS4.
- **CA2.** **Dado** cada pantalla, **cuando** se compara con su diseño aprobado en Claude Design, **entonces** pasa el chequeo de fidelidad del ui-designer.

---

## E — Entrega

### REQ-E01 · Repositorio y commits
**Fuente:** Formato de entrega · **Prioridad:** Must

- **CA1.** **Dado** el repositorio, **cuando** se revisa el historial, **entonces** hay un primer commit, commits de avance por fase y un último commit, todos con mensajes en español y sin atribución de IA.
- **CA2.** **Dado** el envío del enlace del repositorio y las notificaciones por correo con "Responder a todos", **cuando** se entrega, **entonces** quedan a cargo del postulante (fuera del software).

### REQ-E02 · Backend y frontend dockerizados y comunicados
**Fuente:** Entrega ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** un clon limpio con `.env` (copiado de `.env.example`), **cuando** se ejecuta `docker compose up -d --build`, **entonces** levantan postgres, migrator (termina OK), api, web (nginx) y mailpit.
- **CA2.** **Dado** el stack arriba, **cuando** se abre `http://localhost:4200` y se inicia sesión, **entonces** funciona sin errores de CORS: nginx hace proxy de `/api`, `/AbpUserConfiguration`, `/signalr`, `/swagger` y `/health` al contenedor api.
- **CA3.** **Dado** el stack, **cuando** se consulta `/health`, **entonces** responde 200 con el chequeo de PostgreSQL.
- **CA4.** **Dado** `scripts/smoke.ps1` o `scripts/smoke.sh`, **cuando** se ejecutan, **entonces** levantan el stack, esperan `/health` y corren newman en verde.

### REQ-E03 · Serilog para creación, actualización y eliminación
**Fuente:** Entrega ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** que se crea, modifica o elimina cualquier entidad, **cuando** se revisa `App_Data/Logs/audit-*.json`, **entonces** hay un evento Information de categoría `Audit` con la entidad, el Id, la operación, el usuario, la hora y el `CorrelationId` (lo escribe `EntityChangeLoggingInterceptor`).
- **CA2.** **Dado** esos eventos, **cuando** se buscan contraseñas, correos o identificaciones en claro, **entonces** no aparecen (están enmascarados o excluidos).

### REQ-E04 · Serilog para errores, alertas e inicios de sesión
**Fuente:** Entrega ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** un login exitoso o fallido, **cuando** se revisa `app-*.log`, **entonces** hay un evento Information (éxito) o Warning (fallo, con el resultado) de categoría `Security`, sin la contraseña.
- **CA2.** **Dado** un logout, un token revocado, un lockout, un rechazo de usuario o un conflicto de sesión de punto, **cuando** ocurre, **entonces** se registra un Warning de categoría `Security`.
- **CA3.** **Dado** una `UserFriendlyException`, **cuando** ocurre, **entonces** se registra como Warning. Una excepción no controlada se registra como Error con su stack trace.
- **CA4.** **Dado** una petición, **cuando** se registra, **entonces** el log incluye `CorrelationId`, que también vuelve en la cabecera `X-Correlation-Id`.

### REQ-E05 · Carpeta AI con skills y prompts
**Fuente:** Entrega · **Prioridad:** Must

- **CA1.** **Dado** la carpeta `AI/`, **cuando** se revisa, **entonces** contiene `README.md`, `PLAN-DESARROLLO.md`, `ORQUESTACION.md`, `TABLERO.md`, `agents/`, `skills/` y `prompts/` (usuario, agentes, registro e índice).
- **CA2.** **Dado** `node AI/scripts/sync-ai-folder.mjs`, **cuando** se ejecuta, **entonces** `AI/agents` y `AI/skills` quedan iguales a `.claude/agents` y `.claude/skills`.

### REQ-E06 · Estructura de carpetas Backend y Frontend
**Fuente:** Entrega ("estructura de carpetas Backend, Frontend") · **Prioridad:** Must

- **CA1.** **Dado** la raíz del repositorio, **cuando** se revisa, **entonces** existen `backend/` (Backend) y `frontend/` (Frontend), y el README raíz explica la equivalencia (S-02).

### REQ-E07 · README de cada proyecto
**Fuente:** Entrega ("(Obligatorio)") · **Prioridad:** Must

- **CA1.** **Dado** `README.md` (raíz), `backend/README.md` y `frontend/README.md`, **cuando** se leen, **entonces** explican: requisitos, configuración por variables de entorno (sin secretos), cómo ejecutar local y con Docker, credenciales demo por rol, pruebas y estructura.
- **CA2.** **Dado** un evaluador que sigue el README raíz en un clon limpio, **cuando** termina los pasos, **entonces** tiene el sistema funcionando.

### REQ-E08 · Scripts de los stored procedures y funciones
**Fuente:** Entrega ("adjuntar script de los Stored Procedures o funciones") · **Prioridad:** Must

- **CA1.** **Dado** `backend/db/StoreProcedure/`, **cuando** se revisa, **entonces** están los `.sql` del `01_` al `07_` (idempotentes, `CREATE OR REPLACE`) y un `README.md` con la firma, el propósito, el consumidor y un ejemplo de cada uno.
- **CA2.** **Dado** cada script, **cuando** se ejecuta dos veces en psql, **entonces** no falla.

### REQ-E09 · Colección Postman
**Fuente:** Entrega ("archivo de Postman con los CRUD de cada tabla y de las funciones del registro de usuarios y Login") · **Prioridad:** Must

- **CA1.** **Dado** `postman/GimnasioAtencion.postman_collection.json`, **cuando** se abre, **entonces** tiene: Auth (login por rol y logout), Registro y aprobación de usuarios, una carpeta por cada una de las 16 tablas con su CRUD, el flujo completo de atención y casos negativos.
- **CA2.** **Dado** el entorno docker, **cuando** se ejecuta `npx newman run … -e postman/docker.postman_environment.json`, **entonces** todas las pruebas pasan.
- **CA3.** **Dado** la colección y los entornos, **cuando** se revisan, **entonces** no contienen secretos reales, sólo contraseñas demo documentadas.
