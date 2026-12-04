# Dashboard — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Dashboard · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI08, REQ-UI09, REQ-UI10 · Ruta: `/app/dashboard` (`modules/dashboard/dashboard`) · Permiso: `Pages.Dashboard` (sólo Admin)

## Layout
1. Tarjeta de filtro: Desde, Hasta (`vm-date`), atajos (Hoy, 7 días, 30 días, Este mes), botón "Aplicar".
2. Sección Usuarios: 8 KPI (`g4`) + tabla "Indicadores por rol". No depende del rango.
3. Sección Puntos: gráfico de barras agrupadas emitidos vs atendidos por punto (2/3) + barras horizontales por tipo de atención (1/3) + tabla detalle por punto.
4. Sección Personal: tabla de Asesores (3/5) y de Supervisores (2/5).
Colores del gráfico: Emitidos `#BFD3F5`, Atendidos `#1F5FD1` (distintos por luminosidad). Cada gráfico lleva `aria-label` y una tabla equivalente.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Filtro | `vm-page-toolbar` + 2× `vm-date` | `max` hoy; validación `DateRangeInvalid` (Desde ≤ Hasta, ≤ 366 días) antes de consultar |
| KPI | `vm-stat-card` ×8 | total, con sesión activa, sin sesión, activos, inactivos, pendientes (enlace), rechazados, bloqueados (detalle "2 BLO · 1 bloqueo temporal") |
| Gráficos | `vm-chart` | `type=bar` agrupado; `type=bar` horizontal; `[series]`, `[categories]`, `[height]` |
| Tablas | `vm-data-grid` sin paginación | columnas numéricas alineadas a la derecha |
| Estados | `vm-empty-state`, alerta, skeleton | |

## Campos y validaciones
| Campo | Tipo | Reglas | Mensaje (clave L) |
|---|---|---|---|
| from, to | date | `from ≤ to`, máximo 366 días, por defecto hoy | `DateRangeInvalid` |

## Estados
carga: `vm-loading-bar` + skeleton · error: alerta "No se pudieron cargar los indicadores" + Reintentar (conserva el filtro) · vacío: "No hay turnos en este rango" · validación: error en ambos campos + mensaje, sin consulta · sin permiso: el guard redirige a Bienvenida (403 del API).

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Dashboard.From` / `Dashboard.To` | Desde / Hasta | From / To |
| `Dashboard.Apply` | Aplicar | Apply |
| `Dashboard.Today` / `Last7Days` / `Last30Days` / `ThisMonth` | Hoy / Últimos 7 días / Últimos 30 días / Este mes | Today / Last 7 days / Last 30 days / This month |
| `Dashboard.RangeHint` | Rango por defecto: hoy · máximo 366 días | Default range: today · max 366 days |
| `Dashboard.Users` | Usuarios | Users |
| `Dashboard.TotalUsers` | Total de usuarios | Total users |
| `Dashboard.WithSession` / `WithoutSession` | Con sesión activa / Sin sesión | With active session / No session |
| `Dashboard.Active` / `Inactive` / `Pending` / `Rejected` / `Blocked` | Activos / Inactivos / Pendientes / Rechazados / Bloqueados | Active / Inactive / Pending / Rejected / Blocked |
| `Dashboard.BlockedDetail` | {0} en estado BLO · {1} con bloqueo temporal | {0} BLO · {1} temporarily locked |
| `Dashboard.ByRole` | Indicadores por rol | Indicators by role |
| `Dashboard.Desks` | Puntos de atención | Desks |
| `Dashboard.TicketsByDesk` | Turnos por punto de atención | Tickets per desk |
| `Dashboard.Issued` / `Attended` / `Annulled` / `PendingTickets` | Emitidos / Atendidos / Anulados / Pendientes | Issued / Attended / Annulled / Pending |
| `Dashboard.ByAttentionType` | Emitidos por tipo de atención | Issued by attention type |
| `Dashboard.AvgWait` / `AvgAttention` | Espera prom. / Atención prom. | Avg wait / Avg attention |
| `Dashboard.Advisors` / `Supervisors` | Asesores / Supervisores | Advisors / Supervisors |
| `Dashboard.Completed` / `Annuls` | Finalizadas / Anuladas | Completed / Annulled |
| `Dashboard.UsersCreated` | Usuarios creados | Users created |
| `Dashboard.NoTicketsInRange` | No hay turnos en este rango | No tickets in this range |
| `Dashboard.LoadError` | No se pudieron cargar los indicadores. | Could not load indicators. |

(`DateRangeInvalid` ya existe.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| KPI usuarios | `Dashboard.GetUserIndicators` | `UserIndicatorsDto` |
| Puntos | `Dashboard.GetDeskIndicators(DateRangeInput)` | `ListResultDto<DeskIndicatorDto>` |
| Personal | `Dashboard.GetStaffIndicators(DateRangeInput)` | `StaffIndicatorsDto` |

## Variantes por rol
Sólo Admin. Supervisor/Asesor: sin ítem de menú y redirigidos por el guard.
