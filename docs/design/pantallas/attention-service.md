# Atención al socio — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Attention · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI15, REQ-R04, R07–R11, R13, REQ-B10–B14, B19–B22, B28, B29 · Ruta: `/app/attention/service` · Permiso: `Pages.Attention.Attentions` (+ `.Create`, `.Edit`); sesión de punto: `Pages.Attention.DeskSessions`; registro de socio: `Pages.Members.Members.Create`; procesos: `Pages.Memberships.Memberships[.Create/.Edit/.ChangeStatus]`, `Pages.Memberships.Payments.Create`

## Layout
Shell Asesor. Un único componente contenedor con un `vm-stepper` (5 pasos) y un panel por paso. Header: `vm-desk-session-badge` (3 estados). Pasos:
1. **Sesión** — tarjeta central "Abre sesión en tu punto" (punto asignado, compañero, botón primario).
2. **Cola** — tabla de turnos pendientes del punto ordenados por hora (turno, proceso, emitido, espera, "Tomar turno").
3. **Socio** — cabecera del turno en curso; búsqueda por identificación; encontrado → tarjeta "Usar este socio"; no encontrado → vacío + "Registrar socio" → formulario de alta (2 columnas).
4. **Proceso** — pestañas de procesos del turno + "+ Agregar otro proceso"; panel según el tipo (INS, PAG, CPL, CFP, CAN) y columna lateral de resultado/errores/procesos del turno.
5. **Cierre** — "Agregar otro proceso", "Finalizar atención", "El socio no se presentó" (anula con motivo).

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Pasos | **nuevo `vm-stepper`** | `[steps]`, `[current]`; pasos hechos con check |
| Badge de sesión | **nuevo `vm-desk-session-badge`** | `[state]`: `none` \| `active` \| `closed`; muestra punto y cronómetro |
| Cola | `vm-data-grid` sin paginación | acción "Tomar turno" (primaria para el primero) |
| Búsqueda | `vm-form-field` + `vm-input` (`inputmode=numeric`, `maxlength=13`) | validador `VmValidators.identification` |
| Registro de socio | `vm-form-field` + `vm-input` + `vm-date` | validadores `identification`, `mobilePhone`, `minAge(16)`, `notEqualTo('phone')` |
| Planes | **nuevo `vm-option-card`** | plan, precio, duración, chips de beneficios |
| Código de turno | **nuevo `vm-ticket-code`** (size md) | en la cabecera del turno |
| Formas de pago | `vm-select` | `PaymentMethod.GetLookup` |
| Diálogos | `vm-modal-*`, `VmConfirmService` | agregar proceso, "no se presentó" |
| Heartbeat | servicio del componente | cada 60 s; al recibir `DeskSessionClosed` → badge `closed` y vuelve al paso 1 |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| identification | texto | 10–13 dígitos | `InvalidIdentification` |
| birthDate | fecha | edad ≥ 16 a la fecha de inscripción | `MemberTooYoung` |
| firstName, lastName | texto | 1–50 | `FieldRequired` |
| email | email | ≤ 120 | `EmailInvalid` |
| phone, emergencyContactPhone | texto | `^09\d{8}$`; emergencia ≠ celular | `InvalidMobilePhone`, `EmergencyPhoneEqualsPhone` |
| address | texto | 15–120 tras `Trim()`; contador | `AddressLengthInvalid` |
| emergencyContactName | texto | 1–100 | `FieldRequired` |
| planId, paymentMethodId (INS) | radio/select | obligatorios; plan activo | `PlanInactive` |
| amount (PAG) | decimal | > 0, ≤ 2 decimales | `PaymentAmountInvalid` |
| newPlanId (CPL) | radio | distinto al actual, activo | `SamePlan`, `PlanInactive` |
| paymentMethodId (CFP) | select | distinta a la actual | `SamePaymentMethod` |
| reason (CAN opcional / "no se presentó" obligatorio) | textarea | ≤ 250 | `AnnulReasonRequired` |

## Estados
- **Paso 1:** sin sesión · abriendo · `DeskOccupied` (alerta con quién lo ocupa y desde cuándo) · `AdvisorNotAssignedToDesk` · `DeskInactive`.
- **Paso 2:** cola con turnos · vacía ("No hay turnos en espera") · cargando · `AdvisorHasAttentionInProgress`.
- **Paso 3:** encontrado · no encontrado · validación de formato · registro con errores · guardando · `MemberAlreadyRegistered`.
- **Paso 4:** panel por proceso + éxito ("Inscripción registrada…") + errores `MemberHasCurrentMembership`, `PlanInactive`, `PaymentAmountInvalid`, `SamePaymentMethod`, `MembershipNotCurrent`.
- **Paso 5:** `MemberRequiredToComplete`; éxito con toast y regreso a la cola.
- **Transversal:** sesión cerrada por otro (badge rojo, vuelve al paso 1); admin/supervisor → el guard redirige.
Móvil ≤ 768: una columna, botones de ancho completo ≥ 44 px, acción primaria al final.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Service.StepSession` / `StepQueue` / `StepMember` / `StepProcess` / `StepClose` | Sesión / Cola / Socio / Proceso / Cierre | Session / Queue / Member / Process / Close |
| `Service.OpenSessionTitle` | Abre sesión en tu punto | Open a session at your desk |
| `Service.OpenSessionHint` | Estás asignado al {0}. Mientras tengas la sesión abierta nadie más puede operar en ese punto. | You are assigned to {0}. While open, nobody else can operate it. |
| `Service.OpenSession` | Abrir sesión en el {0} | Open session at {0} |
| `Service.DeskSessionNone` / `Active` / `Closed` | Sin sesión de punto / {0} · Sesión activa · {1} / Sesión cerrada | No desk session / {0} · Active session · {1} / Session closed |
| `Service.DeskOccupiedBy` | El {0} está ocupado. {1} tiene la sesión abierta desde las {2}. Pídele que cierre su sesión o avisa a tu supervisor. | {0} is busy. {1} has the session open since {2}. |
| `Service.NoDeskAssigned` | Aún no tienes un punto asignado. | You have no desk assigned. |
| `Service.SessionClosedTitle` | Tu sesión de punto fue cerrada. | Your desk session was closed. |
| `Service.SessionClosedBody` | Vuelve a abrirla para seguir atendiendo. | Reopen it to keep attending. |
| `Service.BackToStep1` | Volver al paso 1 | Back to step 1 |
| `Service.Queue` | Cola del {0} | Queue for {0} |
| `Service.QueueHint` | {0} turnos pendientes · ordenados por hora de emisión | {0} pending tickets · by issue time |
| `Service.Ticket` / `Process` / `Issued` / `Waiting` | Turno / Proceso / Emitido / Espera | Ticket / Process / Issued / Waiting |
| `Service.TakeTicket` | Tomar turno | Take ticket |
| `Service.QueueEmpty` | No hay turnos en espera | No tickets waiting |
| `Service.QueueEmptyHint` | Cuando un supervisor emita un turno para tu punto aparecerá aquí. | It will appear when a supervisor issues one for your desk. |
| `Service.GoToCurrent` | Ir a la atención en curso | Go to current attention |
| `Service.IdentificationNumber` | Número de identificación | Identification number |
| `Service.Search` | Buscar | Search |
| `Service.UseThisMember` | Usar este socio | Use this member |
| `Service.MemberNotFound` | No encontramos un socio con {0} | No member found with {0} |
| `Service.MemberNotFoundHint` | Puedes registrarlo ahora y continuar con el turno. | You can register them now and continue. |
| `Service.RegisterMember` | Registrar socio | Register member |
| `Service.RegisterAndContinue` | Registrar y continuar | Register and continue |
| `Service.RegisterTakenFromSearch` | Tomada de la búsqueda. | Taken from the search. |
| `Service.Enroll` | Inscribir y registrar pago | Enroll and register payment |
| `Service.Enrolled` | Inscripción registrada. Membresía activa hasta el {0} · pago de {1}. | Enrolled. Membership active until {0} · payment {1}. |
| `Service.AddProcess` | Agregar otro proceso | Add another process |
| `Service.AddProcessHint` | Mismo turno y mismo socio | Same ticket and member |
| `Service.AddProcessTab` | + Agregar otro proceso | + Add another process |
| `Service.ProcessInProgress` | {0} · en curso | {0} · in progress |
| `Service.ProcessesOfTicket` | Procesos de este turno | Processes of this ticket |
| `Service.Plan` / `PaymentMethod` / `Validity` / `InitialPayment` | Plan / Forma de pago / Vigencia / Pago inicial a registrar | Plan / Payment method / Validity / Initial payment |
| `Service.ActiveMembership` | Membresía vigente: {0} · hasta {1} · forma de pago: {2} | Current membership: {0} · until {1} · payment: {2} |
| `Service.Amount` | Monto (USD) | Amount (USD) |
| `Service.RegisterPayment` | Registrar pago | Register payment |
| `Service.CurrentPlan` / `NewPlan` | Plan actual / Plan nuevo | Current plan / New plan |
| `Service.ChangePlan` | Cambiar de plan | Change plan |
| `Service.ChangePlanWarning` | La membresía actual pasará a Reemplazada y se creará una nueva en Cambio de plan. No hay prorrateo: si hay diferencia, registra un proceso de Pago. | The current membership becomes Replaced and a new Plan change one is created. No proration. |
| `Service.CurrentMethod` / `NewMethod` | Forma actual / Forma nueva | Current / New method |
| `Service.ChangeMethodHint` | Se guarda quién y cuándo hizo el cambio. | Who and when is recorded. |
| `Service.SaveChange` | Guardar cambio | Save change |
| `Service.CancelMembership` | Cancelar membresía | Cancel membership |
| `Service.CancelWarning` | La membresía quedará Cancelada y su fecha de fin pasará a hoy ({0}). | The membership will be Cancelled and end today ({0}). |
| `Service.CancelReasonOptional` | Motivo (opcional) | Reason (optional) |
| `Service.ProcessDone` | Proceso {0} completado para {1}. | Process {0} completed for {1}. |
| `Service.FinishAttention` | Finalizar atención | Finish attention |
| `Service.NoShow` | El socio no se presentó | Member did not show up |
| `Service.NoShowTitle` | El socio no se presentó | Member did not show up |
| `Service.NoShowHint` | {0} se anulará y saldrá de la cola | {0} will be annulled |
| `Service.Finished` | Turno {0} finalizado. Volviendo a la cola. | Ticket {0} finished. Back to queue. |
| `Service.OnlyAdvisors` | Pantalla sólo para Asesores | Advisors only |

(Errores del dominio — `DeskOccupied`, `DeskSessionRequired`, `MemberTooYoung`, `MemberHasCurrentMembership`, etc. — ya existen en el contrato.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Sesión de punto | `DeskSession.GetMyCurrent / Open / Heartbeat / Close` | `DeskSessionDto` |
| Cola / tomar | `Attention.GetMyQueue`, `GetCurrent`, `Start` | `QueueItemDto`, `TicketDetailDto`, `StartAttentionInput` |
| Buscar / registrar socio | `Member.GetByIdentification`, `CreateOrEdit` | `MemberDto?`, `CreateOrEditMemberDto` |
| Identificar | `Attention.IdentifyMember` | `IdentifyMemberInput` |
| INS | `Membership.Enroll` (+ `Plan.GetLookup`, `PaymentMethod.GetLookup`) | `EnrollInput` → `EnrollOutput` |
| PAG | `Payment.Create`, `Membership.GetCurrentByMember` | `CreatePaymentInput` |
| CPL | `Membership.ChangePlan` | `ChangePlanInput` |
| CFP | `Membership.ChangePaymentMethod` | `ChangePaymentMethodInput` |
| CAN | `Membership.Cancel` | `CancelMembershipInput` |
| Otro proceso / cierre | `Attention.AddProcess`, `Complete`, `Annul` | `AddProcessInput`, `EntityDto<int>`, `AnnulAttentionInput` |

## Variantes por rol
Sólo Asesor. El badge de sesión de punto aparece en el header de cualquier pantalla del Asesor mientras tenga sesión.
