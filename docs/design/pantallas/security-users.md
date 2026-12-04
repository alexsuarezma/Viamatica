# Usuarios (grid + carga masiva) — handoff
Artboards: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Users · https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-UserImport · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI11, UI12, UI13, UI22, REQ-B01–B08, B27, UI03/04 · Ruta: `/app/security/users` · Permiso: `Pages.Security.Users` (+ `.Create`, `.Edit`, `.Delete`, `.Approve`, `.ChangeStatus`, `.Import`)
Alineación hecha (2026-12-04, decisión del usuario): el artboard `UserForm` (crear y editar) ahora usa **un solo rol** con tarjetas de selección única (`role="radiogroup"`; pestaña "Rol" con el nombre elegido) y el campo **Identificación** (`^\d{10,13}$`, `inputmode="numeric"`, ayuda "Cédula o RUC, de 10 a 13 dígitos. Se guarda cifrada."). El switch de activo aclara que un usuario creado por Supervisor queda Pendiente. Claves nuevas: `User.Identification` = Identificación; `User.IdentificationHint` = Cédula o RUC, de 10 a 13 dígitos. Se guarda cifrada.; `User.RoleSingleHint` = Selecciona un rol. Cada usuario tiene un solo rol y sus permisos son los de ese rol. El artboard Backoffice fue retirado; `Welcome` lo reemplaza.

## Layout
Shell + (Admin) alerta de pendientes → tarjeta con toolbar (búsqueda, estado, rol, "Con bloqueo temporal", Carga masiva, Nuevo usuario) → grid → paginación. Diálogos: formulario, rechazo (motivo), confirmación de estado, `UserImport`.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Toolbar | `vm-page-toolbar` + `vm-select` ×2 + checkbox | `[(search)]`; filtros del servidor `filter`, `statusId`, `roleName`, `isLockedOut` |
| Grid | `vm-data-grid` | columnas: usuario (userName + nombre), correo, rol, estado (`vm-status-badge` ACT/PEN/REC/INA/BLO), sesión (punto verde "Activa"/gris "Sin sesión"), creado por; `vmRowActions` |
| Acciones fila | botones de ícono con `aria-label` | ACT: editar, cambiar estado (Inactivar/Bloquear), eliminar · PEN: Aprobar (primario) / Rechazar · INA: editar, Activar · BLO o bloqueo temporal: Desbloquear · REC: sólo ver |
| Bloqueo temporal | texto bajo el badge ACT | "Bloqueo temporal hasta HH:mm" |
| Formulario | `vm-modal-header/footer`, `vm-form-field`, `vm-input`, `vm-select`, `vm-password-requirements` | un solo `vm-select` de rol (Supervisor/Asesor) |
| Rechazo | modal pequeño con textarea | motivo obligatorio ≤ 250 + contador |
| Confirmación | `VmConfirmService` | inactivar, bloquear, eliminar |
| Importación | `UserImport` con `vm-file-upload` + `vm-import-result` | ver abajo |

## Campos y validaciones (formulario)
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| name, surname | texto | obligatorios, ≤ 64 | `FieldRequired` |
| emailAddress | email | obligatorio, ≤ 256, formato | `EmailInvalid` |
| identification | texto | 10–13 dígitos (`VmValidators.identification`) | `InvalidIdentification` |
| userName | texto | 10–24, empieza con letra, ≥ 2 dígitos, sólo A–Z a–z 0–9 y `.` (`VmValidators.userName`) | `UserNameRulesMessage` |
| roleName | select | `Supervisor` \| `Asesor` | `RoleNotAssignable` |
| password | password (sólo alta) | 10–30, mayúscula, minúscula, número, especial, sin espacios | `PasswordRulesMessage` |
| reason (rechazo) | textarea | 1–250 | `RejectReasonRequired` |

## Estados
vacío: "No encontramos usuarios" + Limpiar filtros · carga: skeleton + `vm-loading-bar` · error: estado de error del grid + Reintentar · validación: borde rojo y mensaje bajo el campo; error de servidor (p. ej. `EmailAlreadyExists`) como alerta dentro del modal que sigue abierto · éxito: toast ("Usuario aprobado correctamente", "Usuario creado. Queda pendiente de aprobación.") · `LastAdministratorCannotBeRemoved` / `CannotModifyProtectedUser`: toast de error y acciones deshabilitadas con tooltip.

## Carga masiva (`UserImport`)
Pasos: 1) descargar plantilla `.xlsx`/`.csv` (`GET /api/import/users/template`), chips con las columnas `UserName, Name, Surname, EmailAddress, Identification, Role, Password (opcional)`; 2) `vm-file-upload` (`accept=.xlsx,.csv`, `maxSizeMb=5`). Estados: inicial, archivo seleccionado (nombre, tamaño, filas; Supervisor ve aviso "quedarán pendientes de aprobación"), procesando (barra + botón ocupado), resultado con errores (`vm-import-result`: total/exitosos/fallidos + tabla fila/campo/mensaje + "Descargar errores"), resultado sin errores, rechazo previo (extensión, `ImportFileTooLarge`, `ImportTooManyRows`). Al cerrar con éxito se refresca el grid.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Users.SearchPlaceholder` | Buscar por usuario, nombre o apellido | Search by user, name or surname |
| `Users.AllStatuses` / `AllRoles` | Todos los estados / Todos los roles | All statuses / All roles |
| `Users.WithTemporaryLock` | Con bloqueo temporal | With temporary lock |
| `Users.TemporaryLockUntil` | Bloqueo temporal hasta {0} | Temporarily locked until {0} |
| `Users.NewUser` | Nuevo usuario | New user |
| `Users.BulkImport` | Carga masiva | Bulk import |
| `Users.Session` / `SessionActive` / `NoSession` | Sesión / Activa / Sin sesión | Session / Active / No session |
| `Users.CreatedBy` | Creado por | Created by |
| `Users.Approve` / `Reject` / `Unlock` / `Activate` | Aprobar / Rechazar / Desbloquear / Activar | Approve / Reject / Unlock / Activate |
| `Users.Deactivate` / `Block` | Inactivar / Bloquear | Deactivate / Block |
| `Users.PendingBanner` | {0} usuarios esperan tu aprobación. | {0} users await your approval. |
| `Users.SupervisorBanner` | Los usuarios que crees quedan pendientes de aprobación. Aquí sólo ves los que creaste tú. | Users you create stay pending approval. You only see the ones you created. |
| `Users.RejectTitle` | Rechazar usuario | Reject user |
| `Users.RejectReason` | Motivo del rechazo | Rejection reason |
| `RejectReasonRequired` | Escribe el motivo del rechazo (máx. 250 caracteres). | Enter the rejection reason (max 250 characters). |
| `Users.ConfirmBlock` | ¿Bloquear a {0}? Se cerrarán sus sesiones abiertas y su sesión de punto. | Block {0}? Their open sessions will be closed. |
| `Users.Approved` | Usuario {0} aprobado correctamente | User {0} approved |
| `Users.CreatedPending` | Usuario creado. Queda pendiente de aprobación. | User created. Pending approval. |
| `Users.CreatedActive` | Usuario creado y activado | User created and activated |
| `Users.CreateSubtitleSupervisor` | Quedará pendiente de aprobación | Will be pending approval |
| `Users.NoResults` | No encontramos usuarios | No users found |
| `Users.Import.Title` | Carga masiva de usuarios | Bulk user import |
| `Import.Step1` / `Step2` | Paso 1 · Descarga la plantilla / Paso 2 · Sube el archivo | Step 1 · Download the template / Step 2 · Upload the file |
| `Import.DropHere` | Arrastra el archivo aquí | Drop the file here |
| `Import.Constraints` | .xlsx o .csv · máximo 5 MB · hasta 1000 filas | .xlsx or .csv · max 5 MB · up to 1000 rows |
| `Import.Run` | Importar {0} filas | Import {0} rows |
| `Import.Processing` | Importando… No cierres esta ventana. | Importing… Do not close this window. |
| `Import.Finished` | Importación finalizada | Import finished |
| `Import.Total` / `Succeeded` / `Failed` | Total / Exitosos / Fallidos | Total / Succeeded / Failed |
| `Import.RowErrors` | Errores por fila | Row errors |
| `Import.Row` / `Field` / `Message` | Fila / Campo / Mensaje | Row / Field / Message |
| `Import.DownloadErrors` | Descargar errores | Download errors |
| `Import.SupervisorPendingNote` | Los usuarios importados quedarán pendientes de aprobación por un Administrador. | Imported users will be pending approval. |
| `Import.OnlyXlsxCsv` | Sólo se aceptan archivos .xlsx o .csv. | Only .xlsx or .csv files are accepted. |
| `Import.PasswordHint` | Sin contraseña, el sistema genera una y envía un correo de restablecimiento. | Without a password, one is generated and a reset email is sent. |

(Las claves `Import.*` son compartidas con Socios.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Listar | `UserAdministration.GetAll` | `GetUsersInput` → `PagedResultDto<UserListDto>` |
| Editar (precarga) | `UserAdministration.GetForEdit` | `GetUserForEditOutput` |
| Crear/editar | `UserAdministration.CreateOrEdit` | `CreateOrEditUserDto` |
| Eliminar | `UserAdministration.Delete` | `EntityDto<long>` |
| Aprobar / Rechazar | `Approve` / `Reject` | `EntityDto<long>` / `RejectUserInput` |
| Estado / Desbloquear | `ChangeStatus` / `Unlock` | `ChangeUserStatusInput` / `EntityDto<long>` |
| Roles asignables | `GetAssignableRoles` | `ListResultDto<RoleLookupDto>` |
| Importar / plantilla | `POST /api/import/users`, `GET /api/import/users/template` | `ImportResultDto` |

## Variantes por rol
- **Admin:** todos los usuarios y todas las acciones; el alta deja al usuario ACT.
- **Supervisor:** sólo sus usuarios (`CreatorUserId`); columnas usuario, rol, estado, creado, aprobación (motivo del rechazo / quién aprobó); acciones limitadas a "ver", Nuevo usuario y Carga masiva; banner informativo; el alta y la carga quedan PEN.
