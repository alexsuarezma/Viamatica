# Asignación de asesores — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-DeskAssignment · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI21, REQ-R03, REQ-R04, REQ-R05, REQ-B29 CA4 · Ruta: `/app/attention/desk-assignments` · Permiso: `Pages.Attention.DeskAssignments` (+ `.Create` asignar, `.Delete` desasignar; forzar cierre usa `Pages.Attention.DeskSessions.ChangeStatus`)

## Layout
Shell Supervisor. Dos columnas: tablero de puntos (grid de 2 tarjetas por fila) + panel lateral fijo de 300 px "Asesores disponibles". Cada tarjeta de punto: cabecera (nombre, cupo "n / 2", badge de estado) → franja de sesión (abierta: usuario, hora, último latido, "Forzar cierre"; libre) → 2 ranuras (asesor con avatar/estado de sesión/"Desasignar" o ranura libre punteada) → botón "Asignar asesor" (deshabilitado "Cupo completo (2 / 2)" o en punto inactivo).

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Tarjeta de punto | tarjeta Metronic `card` + **nuevo `vm-desk-card`** | `[desk]: DeskBoardItemDto`, `(assign)`, `(unassign)`, `(forceClose)` |
| Estado | `vm-status-badge` | punto activo/inactivo |
| Asignar | `vm-modal-header/footer` + `vm-select` | lista de `GetAssignableAdvisors` |
| Confirmaciones | `VmConfirmService` | desasignar, forzar cierre |
| Vacío/carga/error | `vm-empty-state`, skeleton, alerta | |

## Campos y validaciones
| Campo | Tipo | Reglas | Mensaje (clave L) |
|---|---|---|---|
| userId (asesor) | select | obligatorio; sólo asesores ACT sin punto | `FieldRequired` |
| Cupo | regla | máx. 2 asesores ACT; el botón se deshabilita con 2 | `DeskMaxAdvisorsReached` |

## Estados
vacío: "No hay puntos de atención" · carga: skeleton de tarjetas · error: alerta + reintentar · validación/negocio dentro del modal o como alerta del tablero: `DeskMaxAdvisorsReached`, `AdvisorAlreadyAssigned`, `AdvisorHasOpenDeskSession` (con acción "Forzar cierre"), `DeskConcurrentModification` (se recarga el tablero) · éxito: toast "Asesor X asignado al Punto N".

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `DeskAssignments.Capacity` | Cupo {0} / {1} | Capacity {0} / {1} |
| `DeskAssignments.AssignAdvisor` | Asignar asesor | Assign advisor |
| `DeskAssignments.Unassign` | Desasignar | Unassign |
| `DeskAssignments.FullCapacity` | Cupo completo ({0} / {1}) | Full ({0} / {1}) |
| `DeskAssignments.FreeSlot` | Cupo libre | Free slot |
| `DeskAssignments.SessionOpenBy` | Sesión abierta · {0} | Session open · {0} |
| `DeskAssignments.SessionSince` | Desde {0} · último latido hace {1} | Since {0} · last heartbeat {1} ago |
| `DeskAssignments.DeskFree` | Libre · sin sesión abierta | Free · no open session |
| `DeskAssignments.ForceClose` | Forzar cierre | Force close |
| `DeskAssignments.ConfirmForceClose` | ¿Forzar el cierre de la sesión? {0} dejará de operar en el punto y quedará libre. | Force close the session? {0} will stop operating at the desk. |
| `DeskAssignments.AvailableAdvisors` | Asesores disponibles | Available advisors |
| `DeskAssignments.AvailableHint` | Activos y sin punto | Active and without desk |
| `DeskAssignments.OneDeskHint` | Un asesor sólo puede estar en un punto. Para cambiarlo, desasígnalo primero. | An advisor can only be at one desk. Unassign first to move. |
| `DeskAssignments.DeskInactiveNote` | Punto inactivo: no admite asesores ni turnos. | Inactive desk: no advisors or tickets. |
| `DeskAssignments.Assigned` | Asesor {0} asignado a {1} | Advisor {0} assigned to {1} |
| `DeskAssignments.Empty` | No hay puntos de atención | No desks |

(Errores `DeskMaxAdvisorsReached`, `AdvisorAlreadyAssigned`, `AdvisorHasOpenDeskSession`, `DeskConcurrentModification` ya existen.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Tablero | `DeskAssignment.GetDeskBoard` | `ListResultDto<DeskBoardItemDto>` |
| Disponibles | `DeskAssignment.GetAssignableAdvisors` | `ListResultDto<AdvisorLookupDto>` |
| Asignar / Desasignar | `DeskAssignment.Assign` / `Unassign` | `AssignAdvisorInput` / `UnassignAdvisorInput` |
| Forzar cierre | `DeskSession.ForceClose` | `EntityDto<int>` (`openSession.deskSessionId`) |

## Variantes por rol
Sólo Supervisor. Admin y Asesor: 403 / sin ítem de menú.
