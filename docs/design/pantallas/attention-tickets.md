# Turnos — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Tickets · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI14, REQ-R06, REQ-B15–B18 · Ruta: `/app/attention/tickets` · Permiso: `Pages.Attention.Tickets` (+ `.Create` emitir, `.Edit` reasignar, `.Delete` anular)

## Layout
Shell Supervisor. Dos columnas: izquierda (380 px) tarjeta "Emitir turno" + tarjeta de resultado; derecha tablero del día (contadores por estado, filtros, tabla, paginación). El código emitido se muestra grande (72 px, monoespaciada) y se anuncia con `role="status"`.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Tipo de atención | grupo de radio-cards **nuevo `vm-option-card`** | 5 tipos de `AttentionType.GetLookup` (INS, PAG, CPL, CFP, CAN); `fieldset` + `legend` |
| Punto | `vm-form-field` + `vm-select` | `FrontDesk.GetLookup`; deshabilita inactivos y sin asesores con texto aclaratorio |
| Resultado | **nuevo `vm-ticket-code`** | `[code]`, `[size]` (`lg`/`md`), chip de punto, hora |
| Contadores | `vm-stat-card` compacta ×4 | Pendientes, En atención, Finalizados, Anulados |
| Tablero | `vm-data-grid` | columnas: código, tipo, punto, hora, estado (`vm-status-badge` PENDING/IN_PROGRESS/FINISHED/ANNULLED), asesor (+ socio), acciones (sólo PEN: Reasignar, Anular) |
| Filtros | `vm-page-toolbar` | punto, estado, "Sólo los que emití" |
| Reasignar / Anular | `vm-modal-*` + `vm-select` / textarea | motivo obligatorio ≤ 250 |

## Campos y validaciones
| Campo | Tipo | Reglas | Mensaje (clave L) |
|---|---|---|---|
| attentionTypeId | radio | obligatorio, uno de los 5 | `FieldRequired` |
| deskId | select | obligatorio; punto activo con ≥ 1 asesor | `DeskInactive`, `DeskHasNoAdvisors` |
| reason (anular) | textarea | 1–250 | `AnnulReasonRequired` |
| deskId (reasignar) | select | punto válido distinto | `DeskHasNoAdvisors` |

## Estados
vacío: "Aún no hay turnos hoy" · carga: skeleton + `vm-loading-bar` · error: estado de error + reintentar · éxito: tarjeta con el código (INS0007) + toast "Turno INS0007 emitido" · errores de negocio como alertas: `DeskHasNoAdvisors`, `TicketNotPending`, `TicketSequenceExhausted`.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Tickets.Issue` | Emitir turno | Issue ticket |
| `Tickets.AttentionType` | Tipo de atención | Attention type |
| `Tickets.Desk` | Punto de atención | Desk |
| `Tickets.DeskHint` | Sólo puntos activos con al menos un asesor asignado. | Only active desks with at least one advisor. |
| `Tickets.Issued` | Turno emitido | Ticket issued |
| `Tickets.Code` | Código del turno | Ticket code |
| `Tickets.IssuedAt` | emitido a las {0} | issued at {0} |
| `Tickets.IssueAnother` | Emitir otro turno | Issue another |
| `Tickets.IssuedToast` | Turno {0} emitido | Ticket {0} issued |
| `Tickets.TodayBoard` | Tablero del día | Today's board |
| `Tickets.Pending` / `InProgress` / `Finished` / `Annulled` | Pendiente / En atención / Finalizado / Anulado | Pending / In progress / Finished / Annulled |
| `Tickets.OnlyMine` | Sólo los que emití | Only mine |
| `Tickets.Reassign` | Reasignar | Reassign |
| `Tickets.ReassignKeepsCode` | conserva su código | keeps its code |
| `Tickets.Annul` | Anular turno | Annul ticket |
| `Tickets.AnnulHint` | el número no se libera | the number is not released |
| `Tickets.AnnulReason` | Motivo | Reason |
| `AnnulReasonRequired` | Escribe el motivo (máx. 250 caracteres). | Enter the reason (max 250 characters). |
| `Tickets.Empty` | Aún no hay turnos hoy | No tickets today |
| `Tickets.EmptyHint` | Emite el primero con el formulario de la izquierda. | Issue the first one with the form. |

(`DeskHasNoAdvisors`, `DeskInactive`, `TicketNotPending`, `TicketSequenceExhausted` ya existen.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Emitir | `Ticket.Issue` | `IssueTicketInput { attentionTypeId, deskId }` → `TicketDto` |
| Tablero | `Ticket.GetTodayBoard` | `GetTodayBoardInput` → `ListResultDto<TicketDto>` |
| Reasignar / Anular | `Ticket.Reassign` / `Annul` | `ReassignTicketInput` / `AnnulTicketInput` |
| Lookups | `AttentionType.GetLookup`, `FrontDesk.GetLookup` | `LookupDto` |

## Variantes por rol
Sólo Supervisor (cualquier Supervisor emite para cualquier punto válido, S-31). Responsive: formulario arriba y tablero como tarjetas con acciones en línea.
