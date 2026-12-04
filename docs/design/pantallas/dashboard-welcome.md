# Bienvenida — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Welcome · Aprobado: sí — usuario, 2026-12-04 (reemplaza al artboard Backoffice, retirado del canvas)
REQ: REQ-UI05, REQ-UI06, REQ-UI07, REQ-C01 CA1 · Ruta: `/app/welcome` (`modules/dashboard/welcome`) · Permiso: ninguno (cualquier autenticado)
Nota: el artboard `Backoffice` queda como referencia de estilo del Administrador; `Welcome` lo reemplaza.

## Layout
Shell demo27 (sidebar 270 + header). Contenido en `max-width 1200`:
1. Fila: tarjeta oscura (saludo + datos del usuario) `flex 2` · tarjeta "Turnos atendidos hoy" `flex 1`.
2. Zona específica por rol (ver variantes).
Header: título "Bienvenida" (del menú), fecha de negocio a la derecha y, sólo Asesor, el `vm-desk-session-badge`.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Datos del usuario | lista `dl` (nombre, usuario, correo, rol, estado, último acceso) | `vm-status-badge [status]="statusId"` para el estado |
| Turnos atendidos hoy | `vm-stat-card` grande | `label`, `[value]`, chip de alcance ("Total general" / "Los que emitiste" / "Finalizados por ti") |
| Pendientes (Supervisor) | `vm-data-grid` simple sin paginación | columnas usuario, rol, estado (`vm-status-badge`), creado; sin acciones |
| Rechazos recientes (Supervisor) | `vm-data-grid` simple | usuario, estado REC, motivo, fecha |
| Aviso (Admin) | alerta `alert-warning` con enlace | "N usuarios esperan tu aprobación" → `/app/security/users?statusId=PEN` |
| Punto asignado (Asesor) | tarjeta + `vm-status-badge` + botón primario | "Abrir sesión y atender" → `/app/attention/service` |
| Vacío / error | `vm-empty-state` / alerta con "Reintentar" | |

## Campos y validaciones
Sólo lectura. Un único `GetSummary` alimenta toda la pantalla.

## Estados
carga: skeleton de tarjetas · error: alerta + "Reintentar" · vacío: Supervisor sin pendientes → `vm-empty-state` "No tienes usuarios pendientes"; turnos = 0 → "Aún no hay turnos atendidos hoy" · Asesor sin punto → alerta `warning` (S-54) · éxito: n/a.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Welcome.Greeting` | Hola, {0} | Hello, {0} |
| `Welcome.GoodMorning` | Buenos días | Good morning |
| `Welcome.SummaryAdmin` | Este es el resumen de atención de hoy en todos los puntos. | Today's attention summary for all desks. |
| `Welcome.SummarySupervisor` | Aquí tienes los turnos que emitiste hoy y tus usuarios en revisión. | Tickets you issued today and your users under review. |
| `Welcome.SummaryAdvisor` | Abre sesión en tu punto para empezar a atender turnos. | Open a session at your desk to start attending. |
| `Welcome.AttendedToday` | Turnos atendidos hoy | Tickets attended today |
| `Welcome.ScopeAll` / `ScopeSupervisor` / `ScopeAdvisor` | Total general / Los que emitiste / Finalizados por ti | All / Issued by you / Finished by you |
| `Welcome.PendingApprovalsAdmin` | {0} usuarios esperan tu aprobación. | {0} users await your approval. |
| `Welcome.PendingUsers` | Usuarios pendientes de aprobación | Users pending approval |
| `Welcome.PendingUsersHint` | Los creaste tú. Un Administrador debe aprobarlos para que puedan iniciar sesión. | You created them. An Administrator must approve them before they can sign in. |
| `Welcome.RecentRejections` | Rechazos recientes | Recent rejections |
| `Welcome.RejectionReason` | Motivo del rechazo | Rejection reason |
| `Welcome.NoPendingUsers` | No tienes usuarios pendientes | You have no pending users |
| `Welcome.MyDesk` | Mi punto de atención | My desk |
| `Welcome.NoDeskAssigned` | Aún no tienes un punto asignado. Pide a tu supervisor que te asigne uno. | You have no desk yet. Ask your supervisor to assign one. |
| `Welcome.OpenSessionAndAttend` | Abrir sesión y atender | Open session and attend |
| `LastLogin` | Último acceso | Last sign-in |

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Resumen | `Welcome.GetSummary` | `WelcomeSummaryDto` (`scope`, `attendedTicketsToday`, `assignedDesk`, `pendingApprovals`, `recentRejections`, `pendingApprovalsCount`) |

## Variantes por rol
- **Admin:** total general + aviso de aprobaciones pendientes (sin tabla).
- **Supervisor:** turnos que emitió + tablas de pendientes y rechazos (sólo lectura).
- **Asesor:** turnos finalizados por él + tarjeta del punto asignado + badge de sesión en el header.
