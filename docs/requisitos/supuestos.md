# Supuestos de negocio y técnicos

> Versión 1.0 — F0-04 (solution-architect) · 2026-12-04
> Fuentes: `prueba-netcore-angular.md` (enunciado), `AI/PLAN-DESARROLLO.md` (plan aprobado), `CLAUDE.md`.

El enunciado deja huecos que hay que cerrar para implementar y probar. Cada supuesto indica de dónde sale y por qué se tomó.

- **Origen.** `Plan` = decisión ya aprobada en el plan. `Arq.` = propuesta del arquitecto que no cambia el alcance. `Arq. ⚠` = propuesta que conviene que confirme el usuario; también aparece en "Preguntas abiertas" al final.
- **Uso.** Los criterios de aceptación (`criterios-aceptacion.md`) citan los supuestos como `S-xx`.
- **Cambios.** Si el usuario cambia un supuesto, se actualizan los REQ afectados y la trazabilidad.

## Plataforma y alcance

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-01 | La aplicación es **single-tenant** (tenant Default, Id 1) y usa un solo idioma, `es-EC`. No hay selector de tenant ni de idioma. | Plan | La prueba describe una sola cadena de gimnasios; la multi-tenencia de ABP sólo agregaría complejidad. |
| S-02 | La estructura pedida (`Backend`, `Frontend`) se cumple con las carpetas `backend/` y `frontend/`. El README raíz explica la equivalencia. | Plan | Renombrarlas rompería rutas de la plantilla (Docker, NSwag, scripts) sin aportar valor. |
| S-03 | **Hora de negocio:** "hoy", "del día" y la fecha de inscripción se calculan en `America/Guayaquil` con `IBusinessClock`. Los instantes (`*Time`) se guardan en **UTC** (`Clock.Provider = Utc` de ABP). Las fechas de negocio (`BusinessDate`, `StartDate`, `EndDate`, `BirthDate`) se guardan como `date`. | Plan + Arq. | El reinicio diario del código de turno y la edad mínima dependen de la fecha local de Ecuador. Guardar en UTC evita ambigüedades con contenedores en otras zonas. |
| S-04 | Las claves de las entidades nuevas son `int` (el enunciado usa `INTEGER`). Las referencias a usuarios son `bigint`, porque `User` hereda de `AbpUser` con `long`. Los catálogos con código de texto (`userstatus`, `attentiontype`, `membershipstatus`) usan `varchar(3)` como PK. | Arq. | Sigue al enunciado y a la convención `EntityDto<int?>` de CLAUDE.md. Para usuarios los DTO usan `EntityDto<long?>`. |
| S-05 | Las fechas de membresía (`startdate`, `enddate`) se modelan como `date` y no como `DATETIME`. | Arq. | La vigencia de una membresía se mide en días. El enunciado aclara que el esquema "se puede modificar". |

## Roles, usuarios y acceso

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-06 | Los **socios no inician sesión**. "Socio" es la entidad `Member`, no un rol. Los "4 tipos de usuario" del enunciado son 3 roles con login (Administrador, Supervisor, Asesor) más el socio como dato. | Plan | El enunciado sólo describe pantallas para Admin, Supervisor y Asesor. Ninguna interfaz es para el socio. |
| S-07 | **Un rol por usuario.** Las tablas `UserRoles` de ABP se restringen a una fila por usuario. Los roles asignables al crear o editar son **Supervisor** y **Asesor**. El único Administrador es `administrador01`, creado por el seed con la contraseña de `App__AdminPassword`. | Plan + Arq. | `user.rolid` es una FK simple, y el enunciado dice que el Admin crea "supervisores y asesores". |
| S-08 | **El Admin no tiene permisos de los procesos de atención ni de socios** ("SOLO ASESOR"). Sí mantiene los datos maestros: puntos de atención, catálogos de atención, planes, beneficios y catálogos de membresía. En concreto **no** tiene `Pages.Attention.Tickets`, `.DeskAssignments`, `.DeskSessions`, `.Attentions`, `Pages.Members.*`, `Pages.Memberships.Memberships` ni `.Payments`. | Plan + Arq. ⚠ | El plan dice "Admin sin Atención" y también "Puntos de atención (Admin): CRUD". Se interpreta que la restricción "SOLO ASESOR" del enunciado aplica a las **pantallas de atención al socio y de socios**, no a los datos maestros. Ver pregunta P-01. |
| S-09 | El **Supervisor sólo ve los usuarios que él creó** (`CreatorUserId = él`). Puede **crear** e **importar** usuarios, que quedan en PEN. No edita, no elimina, no cambia estados y no aprueba. | Plan + Arq. | En el enunciado el Admin actualiza los usuarios y el Supervisor "agrega". Limitar al Supervisor a crear evita que se salte la aprobación editando. |
| S-10 | **Estados de usuario** (`UserStatus`): `ACT` Activo, `PEN` Pendiente de aprobación, `REC` Rechazado, `INA` Inactivo, `BLO` Bloqueado. Sólo `ACT` inicia sesión. `IsActive` de ABP se deriva del estado (`IsActive = StatusId == ACT`). Transiciones válidas: alta por Admin → `ACT`; alta por Supervisor → `PEN`; `PEN → ACT` (Aprobar) o `PEN → REC` (Rechazar); `ACT ↔ INA`; `ACT → BLO`; `BLO → ACT`. `REC` es final. Nadie puede cambiar su propio estado ni el de `administrador01`. | Plan + Arq. | Cubre "actualizar el estado" (UI de Admin), el flujo de aprobación y los indicadores del dashboard (activos, inactivos, pendientes, bloqueados). |
| S-11 | **Bloqueo.** Hay dos formas: (a) **lockout temporal** de ABP después de 5 intentos fallidos, que dura 900 s y no cambia `StatusId`; (b) estado **`BLO`**, que asigna el Admin. El indicador "bloqueados" cuenta ambos y los desglosa. La acción `Unlock` limpia el lockout y, si el estado es `BLO`, lo pasa a `ACT`. | Plan + Arq. | El plan fija el lockout (5/900 s) y la acción `Unlock`. El enunciado pide indicadores de "bloqueados". |
| S-12 | Cuando un usuario pasa a `INA`, `BLO` o `REC`, o se elimina, se **revocan sus `UserSession` abiertas** y se **cierra su `DeskSession`**. Si se elimina, también se **desasigna** de su punto. | Arq. | Un usuario deshabilitado no debe seguir operando con un token que aún no vence, ni ocupar un cupo del punto. |
| S-13 | **Unicidad de usuario:** `UserName`, correo e identificación son únicos **incluidos los usuarios eliminados**. Un nombre eliminado no se reutiliza. | Plan + Arq. | El plan pide "duplicados incluyendo los borrados" para el usuario. Se extiende a correo e identificación para que una misma persona no tenga dos cuentas. La búsqueda por igualdad funciona sobre columnas cifradas (ADR-002). |
| S-14 | La **identificación del usuario** es obligatoria y usa la misma regla del socio: sólo dígitos, de 10 a 13. | Arq. | El enunciado pide identificación de usuario cifrada pero no da su formato. Se reutiliza el VO `Identification`. |
| S-15 | Reglas de **nombre de usuario**: sólo letras ASCII `A–Z a–z`, dígitos y punto (sin tildes ni `ñ`). Reglas de **contraseña**: además de lo que pide el enunciado, **no admite espacios**. Ya está implementado en `UserValidationRules.cs` y `user-validation.ts`. Las `PasswordOptions` de Identity se alinean a un mínimo de 10. | Arq. (código existente) | "El único carácter especial permitido es el punto" se lee como "sólo letras, dígitos y punto". Los espacios en contraseñas causan errores de captura. |
| S-16 | La **contraseña se protege con hash PBKDF2** (Identity de ABP), no con cifrado reversible. Esto cumple "protegidos (cifrados)". El correo y la identificación se cifran con AES-256 determinístico. | Plan (ADR-002) | Es la práctica estándar (OWASP): nadie necesita leer la contraseña. |
| S-17 | El login acepta **nombre de usuario o correo**. Con correo cifrado la búsqueda por igualdad sigue funcionando. | Arq. | Es el comportamiento estándar de ABP (`UserNameOrEmailAddress`). |
| S-18 | **Recuperación de contraseña:** `SendPasswordResetCode` siempre responde OK, exista o no el correo, para no revelar cuentas. El enlace lleva un código válido por **30 min** y de **un solo uso**. Sólo se envía a usuarios `ACT`. El correo sale por SMTP configurable; en Docker, Mailpit. | Plan + Arq. | Evita la enumeración de usuarios. Un usuario no activo no debe poder recuperar el acceso por esta vía. |
| S-19 | **Roles (tabla `rol`):** el CRUD de roles de la plantilla queda para el Admin. Los 3 roles estáticos no se pueden eliminar ni renombrar. Sus permisos se re-sincronizan desde `RolePermissionMatrix` en cada seed: un cambio manual a un rol estático se sobrescribe. Un rol nuevo no es asignable a usuarios (S-07). | Arq. | Cumple "CRUD de cada tabla" (Postman) sin romper la matriz de permisos aprobada. |
| S-20 | Los permisos de la plantilla `Pages.Users`, `Pages.Users.Activation` y `Pages.Roles` se **reemplazan** por el árbol `Pages.Security.*` (ver contrato de API). El `UserAppService` de la plantilla queda sólo con `ChangePassword` y `ChangeLanguage` (para cualquier autenticado) y `ResetPassword` (Admin). | Plan + Arq. | El plan pide un árbol completo `Pages.{Modulo}.{Recurso}`. |
| S-56 | **Protección del último administrador.** Al renombrar `admin` a `administrador01` se pierde la protección de ABP sobre el usuario `admin`. `UserAdministrationManager` la reemplaza: **no se puede eliminar, desactivar (`INA`/`BLO`), rechazar ni quitar el rol Admin al último usuario `ACT` con rol Admin**, y ningún usuario puede eliminarse, cambiar su propio estado ni quitarse su propio rol. Como sólo el seed crea administradores (S-07), en la práctica `administrador01` queda protegido. | Arq. (nota del code-reviewer) | Evita dejar el sistema sin nadie que apruebe usuarios ni mantenga datos maestros. |
| S-21 | Los **lookups** (`GetLookup`: catálogos, planes activos con beneficios, puntos activos) están disponibles para **cualquier usuario autenticado**. | Arq. | El Asesor necesita los planes y formas de pago para inscribir, y el Supervisor los puntos para emitir turnos, aunque no mantengan esos datos. |

## Puntos de atención y sesiones de punto

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-22 | **Un asesor tiene un solo punto asignado a la vez.** Para cambiarlo de punto hay que desasignarlo primero; no se mueve automáticamente. | Plan | Simplifica la sesión de punto (el asesor abre sesión en "su" punto) y la cola de turnos. |
| S-23 | **Máximo 2 asesores por punto:** se cuentan las asignaciones vigentes de usuarios con rol Asesor en estado `ACT`. Si se reactiva (`INA/BLO → ACT`) un asesor cuyo punto ya tiene 2 asesores `ACT`, la reactivación se **rechaza** hasta desasignarlo. | Plan + Arq. ⚠ | El plan cuenta sólo asesores ACT. Sin la regla de reactivación, un punto podría terminar con 3 asesores activos. Ver pregunta P-04. |
| S-24 | Sólo se asignan usuarios `ACT` con rol Asesor. Un asesor **no se desasigna** si tiene una sesión abierta en ese punto; el Supervisor la cierra antes con `ForceClose`. | Arq. | Evita dejar una sesión huérfana en un punto que ya no corresponde al asesor. |
| S-25 | Un **punto de atención** tiene nombre único (entre no eliminados). No se puede inactivar ni eliminar si tiene una sesión abierta o turnos pendientes del día. Los turnos pendientes se reasignan antes. | Arq. | Protege la operación en curso. |
| S-26 | **Sesión de punto (`DeskSession`):** sólo la abre un asesor asignado a ese punto. El front envía un *heartbeat* cada **60 s**. Una sesión se considera **abandonada a los 15 min** sin heartbeat y se cierra de forma perezosa en `OpenAsync` y periódica con `sp_close_stale_desk_sessions`. El logout cierra la sesión de punto. El Supervisor puede forzar el cierre. | Plan + Arq. | Cumple "los 2 usuarios no pueden acceder ni realizar actividades en el punto al mismo tiempo" sin bloquear un punto para siempre si el navegador se cierra. |
| S-27 | Las operaciones de **`AttentionAppService`** (tomar turno, identificar socio, agregar proceso, finalizar, anular) exigen una **sesión de punto activa** del asesor en el punto del turno (`EnsureActiveAsync`). El mantenimiento de socios y los servicios de membresías y pagos **no** la exigen. | Plan + Arq. ⚠ | "Realizar actividades en el punto" son las atenciones. Exigir la sesión al mantenimiento impediría editar un socio fuera de turno. Ver pregunta P-06. |

## Turnos y atenciones

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-28 | **Ticket 1:N Attention.** El *ticket* es el turno: código, tipo, punto y supervisor. Las *attentions* son los procesos de la visita. Al **emitir** un turno se crea la atención inicial en `PEN` con el tipo del turno. "Agregar otro proceso" crea otra atención del mismo turno y socio. | Plan | Un socio puede pedir varios procesos en una visita (p. ej. inscripción + pago) sin sacar otro turno. |
| S-29 | El **estado del turno se deriva** de sus atenciones: *Pendiente* (todas `PEN`), *En atención* (alguna `ATE`), *Finalizado* (ninguna `PEN/ATE` y al menos una `FIN`), *Anulado* (todas `ANU`). No se guarda una columna de estado en el ticket. | Arq. | Evita estados duplicados e inconsistentes. Las consultas lo calculan (y `fn_welcome_summary` / dashboard en SQL). |
| S-30 | **Código de turno:** la secuencia es **por tipo de atención y por fecha de negocio**, y la comparten todos los puntos. El código es único por día (`BusinessDate`, `Code`). Tope: 9999 por tipo y día; al superarlo se responde `TicketSequenceExhausted`. Un turno anulado no libera su número. | Plan + Arq. | El ejemplo del enunciado (`INS0001`, `PAG0001`) muestra un prefijo por tipo sin punto. Un código único por día evita que dos puntos llamen al mismo "INS0001". |
| S-31 | **Cualquier Supervisor** puede emitir turnos para **cualquier punto activo con al menos un asesor asignado**. Se puede reasignar el punto o anular un turno **sólo mientras está Pendiente**. | Plan + Arq. | El enunciado no ata supervisores a puntos. |
| S-32 | El asesor **atiende un turno a la vez** y toma cualquier turno pendiente de su punto. La UI ordena la cola por hora de emisión (FIFO sugerido). | Arq. | Respeta la exclusividad del punto y deja flexibilidad operativa. |
| S-33 | Para **finalizar** una atención hay que tener el **socio identificado** (`MemberId`). "No se presentó" = anular la atención con motivo. La atención no guarda una referencia a la operación que generó (membresía o pago); la trazabilidad es por socio, asesor y hora. | Arq. ⚠ | El plan define `Attention(TicketId, MemberId?, …)` sin FK a la operación. Ver pregunta P-05. |
| S-34 | **Turnos atendidos del día** = turnos con `BusinessDate = hoy` y al menos una atención `FIN`. Alcance: **Admin**, todos; **Supervisor**, los turnos que él emitió (`SupervisorUserId`, "los que asignó a sus asesores"); **Asesor**, los turnos con alguna atención finalizada por él. | Plan + Arq. | El enunciado define el alcance del Admin y del Supervisor. Para el Asesor se aplica la misma idea con sus propias atenciones (la bienvenida es para todos). |

## Socios

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-35 | El **estado del socio** es Activo/Inactivo (`IsActive`). Un socio **inactivo** no puede inscribirse ni cambiar de plan; sí se puede consultar, cancelar su membresía y reactivar. | Arq. ⚠ | El enunciado pide "actualizar el estado" del socio pero la tabla `member` no tiene estado, y el plan no define un catálogo. Ver pregunta P-03. |
| S-36 | La **identificación del socio no se edita** después del registro. Si se registra una identificación de un socio **eliminado**, se **restaura** ese mismo registro con los datos nuevos en vez de crear otro. | Plan + Arq. | "Los socios solo pueden registrarse una vez y se validan por su número de identificación". El plan exige identificación única también entre borrados. |
| S-37 | La **edad mínima (16)** se compara con la **fecha de registro** del socio (`RegistrationDate`, fecha de negocio del alta). Al editar la fecha de nacimiento se valida contra esa misma `RegistrationDate`. | Plan + Arq. | "Al menos 16 años cumplidos a la fecha de inscripción". El alta del socio ocurre en la inscripción o en el mantenimiento. |
| S-38 | El **correo del socio** es obligatorio, con formato válido, y **no es único** (familiares pueden compartirlo). | Arq. | El enunciado lista el correo como dato a registrar pero no lo exige único. |
| S-39 | La **identificación y el correo del socio también se cifran** con AES-256 determinístico (columnas `varchar(1100)`), igual que los del usuario. Como el cifrado es determinístico, la búsqueda por identificación y el índice único siguen funcionando. | Arq. ⚠ | El enunciado sólo exige cifrar datos de *usuarios*, pero el skill `seguridad-y-logging` y CLAUDE.md piden cifrar la identificación en general. Son datos personales de terceros. Ver pregunta P-02. |
| S-40 | Contacto de emergencia: nombre obligatorio (máx. 100) y teléfono obligatorio con la regla `09` + 8 dígitos, distinto del teléfono del socio. | Arq. | El enunciado pide "nombre y teléfono de un contacto de emergencia". |

## Membresías, planes y pagos

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-41 | **Estados de membresía:** `ACT` Activa, `CPL` Cambio de plan, `REE` Reemplazada, `CAN` Cancelada, `VEN` Vencida. **Vigente** = `ACT` o `CPL`. Un socio tiene **como máximo una vigente** (índice único parcial). | Plan | El enunciado pide un "estado de cambio de plan" sin nombrarlo; se usa `CPL`. |
| S-42 | **Inscripción:** el socio (nuevo o existente) no tiene membresía vigente. `StartDate` = hoy; `EndDate` = `StartDate + DurationMonths` meses. Se registra un **pago inicial** igual al precio del plan con la forma de pago elegida. Socio, membresía y pago se guardan en una sola transacción. | Plan + Arq. | "Se registran los datos personales del socio, el plan a contratar y la forma de pago". |
| S-43 | **Cambio de plan:** el plan nuevo es distinto del actual y está activo. La vigente pasa a `REE`; la nueva se crea en `CPL` con `StartDate` = hoy, **la misma `EndDate`**, la misma forma de pago y `PreviousMembershipId`. **No hay prorrateo**: si hay diferencia de precio, se registra un pago (proceso PAG). | Plan + Arq. | El enunciado fija estado y fecha de fin; no define cómo se cobra la diferencia. |
| S-44 | **Cancelación:** aplica a la vigente. Estado `CAN`, `EndDate` = fecha de negocio de hoy, motivo opcional (máx. 250) y `CancellationDate`. | Plan + Arq. | "Se actualiza el estado y la fecha de fin". |
| S-45 | **Cambio de forma de pago:** sobre la vigente; la forma nueva debe ser distinta y estar activa. Se guarda una fila en `MembershipPaymentMethodChanges` con la forma anterior, la nueva, el usuario (`ChangedByUserId`) y la hora (`ChangeTime`, UTC). | Plan | "Se registra quién y cuándo realizó el cambio". |
| S-46 | **Vencimiento (`VEN`):** una membresía vigente con `EndDate < hoy` está vencida. Se marca `VEN` **de forma perezosa** cuando `MembershipManager` la carga para operar o consultar, y la UI la muestra como vencida aunque todavía no esté marcada. | Arq. ⚠ | El plan define el estado `VEN` pero no quién lo asigna. Ver pregunta P-07 (job diario vs perezoso). |
| S-47 | **Pago:** se asocia a la **membresía vigente** del socio y a una **forma de pago** (por defecto, la de la membresía). Monto > 0 con `decimal(10,2)`. **No se edita**; anular = borrado lógico. Un pago no modifica las fechas de la membresía. | Plan + Arq. | El plan dice "monto > 0; anular = borrado lógico". Un registro financiero no se reescribe. La renovación no está en el alcance. |
| S-48 | En el CRUD, la **"D"** de *membresía* es **Cancelar** (no hay borrado). En *turno* y *atención* es **Anular**. En *pago* es borrado lógico (anulación). | Arq. | Borrar estas entidades destruiría el historial que el enunciado pide conservar ("quién y cuándo"). |
| S-49 | **Plan:** nombre único (entre no eliminados), `DurationMonths` entre 1 y 36, `Price > 0`, `IsActive`. Un plan inactivo no se ofrece para inscripción ni cambio. No se elimina si tiene membresías vigentes. Tiene de 0 a N beneficios; los beneficios se gestionan a través del plan (raíz del agregado). | Arq. | Completa "nombre, descripción, beneficios, duración (meses), precio". |
| S-50 | **Catálogos sembrados son "de sistema"** (`IsSystem`): se puede editar la descripción, pero no el código y no se pueden eliminar, porque las reglas dependen de ellos (`ACT`, `INS`, `FIN`…). Se pueden agregar registros nuevos (no de sistema). | Arq. | Permite el CRUD de cada tabla sin romper el dominio. |
| S-51 | Formas de pago semilla: 1 Efectivo, 2 Tarjeta de crédito, 3 Tarjeta de débito, 4 Transferencia, 5 Débito automático. | Plan | — |

## Dashboard, bienvenida y carga masiva

| ID | Supuesto | Origen | Justificación |
|---|---|---|---|
| S-52 | **Sesión activa** de un usuario = tiene un `UserSession` sin logout, sin revocar y con `ExpirationTime > ahora`. Sin eso, está "sin sesión". | Plan | Hace falta para el indicador "con sesión activa o inactiva". |
| S-53 | **Filtros de fecha del dashboard:** rango inclusivo `From..To` en fechas de negocio. Por defecto, hoy. `From ≤ To` y como máximo **366 días**. | Arq. | Evita consultas sin límite y da un valor por defecto útil. |
| S-54 | **Bienvenida:** muestra a todos sus datos (nombre, usuario, correo, rol, estado, último acceso) y los turnos atendidos hoy según S-34. Al **Supervisor** le muestra además sus usuarios `PEN` (y los `REC` recientes, con el motivo). Al **Admin**, cuántos usuarios esperan su aprobación. Al **Asesor**, su punto asignado. | Plan + Arq. | El enunciado define lo del Supervisor y el Admin; el resto es contexto útil sin costo. |
| S-55 | **Carga masiva:** archivos `.xlsx` o `.csv`, máximo 5 MB y 1000 filas. Cada fila se valida con los mismos managers que el alta manual, en **una UoW por fila**. Las columnas son las del skill `carga-masiva`. Si un usuario no trae contraseña, se genera una y se le envía el correo de restablecimiento. Lo que sube un Supervisor queda `PEN` y lo que sube el Admin, `ACT`. El Supervisor también puede importar usuarios. | Plan | La carga del Supervisor amplía el enunciado, que la pone en la UI del Admin, pero sigue la regla de aprobación. |

---

## Preguntas abiertas (para confirmar con el usuario)

| ID | Pregunta | Recomendación del arquitecto | Supuesto afectado |
|---|---|---|---|
| P-01 | "Admin sin Atención": ¿basta con que el Admin no tenga turnos, atenciones, sesiones de punto ni socios, pero sí mantenga los puntos de atención y los catálogos de atención? | Sí: es lo que dice el plan ("Puntos de atención (Admin): CRUD"). | S-08 |
| P-02 | ¿Se cifran también la identificación y el correo del **socio**? | Sí, determinístico (permite buscar y mantener la unicidad). | S-39 |
| P-03 | ¿El estado del socio es Activo/Inactivo, o hace falta un catálogo? | Activo/Inactivo. | S-35 |
| P-04 | Máximo 2 asesores: ¿se cuentan sólo los `ACT` (plan) o todas las asignaciones vigentes? | Mantener `ACT` (plan) y rechazar la reactivación si el punto está lleno. | S-23 |
| P-05 | ¿Se guarda en la membresía o el pago la atención que los originó (`AttentionId` opcional)? | Opcional y barato; mejora la trazabilidad del dashboard por proceso. | S-33 |
| P-06 | ¿Inscribir, cambiar plan, pagar y cancelar exigen sesión de punto abierta? | No en la API (S-27); la UI las ofrece sólo dentro de la atención. | S-27 |
| P-07 | Vencimiento `VEN`: ¿marcado perezoso o job diario (`PeriodicBackgroundWorker`)? | Perezoso más un job diario liviano en el mismo worker de sesiones. | S-46 |

## Decisiones del usuario sobre las preguntas abiertas (2026-12-04)

| Pregunta | Decisión |
|---|---|
| P-01 Admin y módulo Atención | **Confirmado S-08:** el Admin mantiene puntos de atención y catálogos de atención (tipos, estados); no tiene turnos, asignaciones, sesiones de punto, atenciones, socios, membresías ni pagos. |
| P-02 Cifrado de datos del socio | **Sí:** identificación y correo del socio con AES-256 determinístico (sólo búsqueda por igualdad). |
| P-03 Estado del socio | Se adopta la propuesta del arquitecto (Activo/Inactivo). |
| P-04 Máximo 2 asesores | **Sólo asesores ACT** cuentan; se rechaza reactivar un asesor si deja 3 activos en un punto. |
| P-05 `AttentionId` en membresía/pago | Se adopta la propuesta del arquitecto (opcional, para trazabilidad). |
| P-06 Sesión de punto | **Sólo para tomar y atender turnos;** inscribir, pagar, cambiar plan y cancelar no la revalidan en la API. |
| P-07 Vencimiento `VEN` | **Job diario** en segundo plano (membresías con fecha fin anterior a hoy en America/Guayaquil). |
