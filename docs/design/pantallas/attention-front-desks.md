# Puntos de atención — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-FrontDesks · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI23, REQ-R03, REQ-B23 · Ruta: `/app/attention/front-desks` · Permiso: `Pages.Attention.FrontDesks` (+ `.Create`, `.Edit`, `.Delete`, `.ChangeStatus`)

## Layout
Shell Admin (grupo Atención expandido) → tarjeta con toolbar (búsqueda, estado, "Nuevo punto") → grid → paginación. Modal de alta/edición pequeño (420 px).

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Toolbar | `vm-page-toolbar` + `vm-select` | filtros `filter`, `isActive` |
| Grid | `vm-data-grid` | columnas: nombre, estado (`vm-status-badge` ACT/INA), asesores asignados ("2 / 2" + chips), sesión abierta (usuario + hora o "Libre"); acciones editar, Activar/Inactivar, eliminar |
| Modal | `vm-modal-header/footer`, `vm-form-field`, `vm-input`, `vm-switch` | |
| Confirmación | `VmConfirmService` | eliminar |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| name | texto | 1–50, único entre no eliminados | `FieldRequired`, `DeskNameAlreadyExists` |
| isActive | switch | por defecto activo | — |

## Estados
vacío: "Aún no hay puntos de atención" + CTA · carga: skeleton · error: estado de error del grid · validación: nombre duplicado bajo el campo · éxito: toast `Punto "X" creado correctamente` · error de negocio `DeskInUse` (inactivar o eliminar con sesión abierta o turnos pendientes): alerta/toast con la explicación.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `FrontDesks.NewDesk` | Nuevo punto | New desk |
| `FrontDesks.EditDesk` | Editar punto | Edit desk |
| `FrontDesks.Name` | Nombre | Name |
| `FrontDesks.NameHint` | 1 a 50 caracteres, único. | 1 to 50 characters, unique. |
| `FrontDesks.AssignedAdvisors` | Asesores asignados | Assigned advisors |
| `FrontDesks.OpenSession` | Sesión abierta | Open session |
| `FrontDesks.Free` | Libre | Free |
| `FrontDesks.Active` | Punto activo | Active desk |
| `FrontDesks.ActiveHint` | Si lo inactivas no se podrán emitir turnos para él. | If inactive, no tickets can be issued for it. |
| `FrontDesks.Created` | Punto "{0}" creado correctamente | Desk "{0}" created |
| `FrontDesks.ConfirmDelete` | ¿Eliminar "{0}"? Esta acción no se puede deshacer. | Delete "{0}"? This cannot be undone. |
| `FrontDesks.Empty` | Aún no hay puntos de atención | No desks yet |
| `FrontDesks.EmptyHint` | Crea el primero para que los supervisores puedan asignar asesores y emitir turnos. | Create the first one so supervisors can assign advisors and issue tickets. |

(`DeskNameAlreadyExists` y `DeskInUse` ya existen.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Listar | `FrontDesk.GetAll` | `GetFrontDesksInput` → `PagedResultDto<FrontDeskDto>` |
| Editar | `FrontDesk.GetForEdit` / `CreateOrEdit` | `CreateOrEditFrontDeskDto` |
| Estado | `FrontDesk.ChangeStatus` | `ChangeFrontDeskStatusInput` |
| Eliminar | `FrontDesk.Delete` | `EntityDto<int>` |

## Variantes por rol
Sólo Admin (datos maestros). Supervisor y Asesor no tienen el ítem; los puntos que usan salen de `FrontDesk.GetLookup`.
