# Socios — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Members · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI16, UI17, UI18, REQ-B09–B14, R12, R13 · Ruta: `/app/members` · Permiso: `Pages.Members.Members` (+ `.Create`, `.Edit`, `.Delete`, `.ChangeStatus`, `.Import`)

## Layout
Shell Asesor → tarjeta con toolbar (búsqueda, estado, Carga masiva, Nuevo socio) → grid → paginación. Modal de formulario (640 px, 2 columnas), panel/drawer de historial con pestañas, modal `MemberImport`.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Toolbar | `vm-page-toolbar` + `vm-select` | `filter` (nombre contiene / identificación exacta), `isActive` |
| Grid | `vm-data-grid` | columnas: socio (nombre + identificación), contacto (correo + celular), membresía vigente (badge ACT/CPL/VEN/CAN + plan + fecha), estado (Activo/Inactivo `vm-status-badge`); acciones: historial, editar, Inactivar/Reactivar |
| Formulario | `vm-modal-*`, `vm-form-field`, `vm-input`, `vm-date` | identificación de sólo lectura con candado |
| Historial | `vm-modal`/drawer + pestañas | Membresías, Pagos, Formas de pago (fecha y hora Guayaquil, anterior → nueva, quién), Atenciones |
| Importación | `vm-file-upload` + `vm-import-result` | mismas piezas que Usuarios |
| Confirmación | `VmConfirmService` | inactivar, eliminar |

## Campos y validaciones
Iguales a las del alta en Atención (ver `attention-service.md`): identificación 10–13 dígitos (sólo alta), nombres/apellidos 1–50, nacimiento con edad ≥ 16 a la fecha de registro, correo ≤ 120, celular `^09\d{8}$`, dirección 15–120, contacto 1–100, teléfono de emergencia `^09\d{8}$` distinto del celular. La identificación no se edita (S-36).

## Estados
vacío: "Aún no hay socios registrados" · carga: skeleton · error: estado de error del grid · validación: mensaje bajo el campo · éxito: toast "Socio actualizado correctamente" · `MemberHasCurrentMembership` al eliminar · `MemberTooYoung` · socio inactivo: se muestra badge "Inactivo" y se explica en la confirmación qué deja de poder hacer.
Importación: inicial, resultado con errores (fila/campo/mensaje; ej. `BirthDate` < 16, identificación duplicada, `Phone` inválido), éxito.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Members.SearchPlaceholder` | Nombre, apellido o identificación exacta | Name, surname or exact identification |
| `Members.NewMember` | Nuevo socio | New member |
| `Members.EditMember` | Editar socio | Edit member |
| `Members.CurrentMembership` | Membresía vigente | Current membership |
| `Members.NoCurrentMembership` | Sin membresía vigente | No current membership |
| `Members.History` | Historial | History |
| `Members.Deactivate` / `Reactivate` | Inactivar / Reactivar | Deactivate / Reactivate |
| `Members.ConfirmDeactivate` | ¿Inactivar a {0}? No podrá inscribirse ni cambiar de plan. Podrás consultarlo, cancelar su membresía y reactivarlo. | Deactivate {0}? They cannot enroll or change plan. |
| `Members.IdentificationReadonly` | No se puede modificar después del registro. | Cannot be changed after registration. |
| `Members.Updated` | Socio actualizado correctamente | Member updated |
| `Members.Empty` | Aún no hay socios registrados | No members yet |
| `Members.EmptyHint` | Registra el primero desde Nuevo socio o con la carga masiva. | Register the first one or use bulk import. |
| `Members.Tab.Memberships` / `Payments` / `PaymentMethodChanges` / `Attentions` | Membresías / Pagos / Formas de pago / Atenciones | Memberships / Payments / Payment methods / Attentions |
| `Members.ChangedBy` / `ChangedAt` | Realizado por / Fecha y hora | Changed by / Date and time |
| `Members.TimesInGuayaquil` | Horas en America/Guayaquil. | Times in America/Guayaquil. |
| `Members.Import.Title` | Carga masiva de socios | Bulk member import |
| `Members.Import.TextColumnsHint` | Identificación y teléfonos van como texto para conservar los ceros a la izquierda. | Identification and phones are text to keep leading zeros. |
| `MembershipStatus.ACT` / `CPL` / `VEN` / `CAN` / `REE` | Activa / Cambio de plan / Vencida / Cancelada / Reemplazada | Active / Plan change / Expired / Cancelled / Replaced |

(Claves comunes del campo: `FieldRequired`, `EmailInvalid`, `InvalidIdentification`, `InvalidMobilePhone`, `EmergencyPhoneEqualsPhone`, `AddressLengthInvalid`, `MemberTooYoung` ya existen; `Import.*` compartidas con Usuarios.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Listar | `Member.GetAll` | `GetMembersInput` → `PagedResultDto<MemberListDto>` |
| Editar | `Member.GetForEdit` / `CreateOrEdit` | `CreateOrEditMemberDto` |
| Estado | `Member.ChangeStatus` | `ChangeMemberStatusInput` |
| Eliminar | `Member.Delete` | `EntityDto<int>` |
| Historial | `Member.GetHistory` | `MemberHistoryDto` |
| Importar / plantilla | `POST /api/import/members`, `GET /api/import/members/template` | `ImportResultDto` |

## Variantes por rol
Sólo Asesor. Admin y Supervisor reciben 403 y no ven el ítem.
