# Shell — menú lateral por rol — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Shell · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI19, UI20, REQ-B26 · Ruta: layout `app/app.component.html` · Permiso: ítems filtrados por `permissionName`

## Layout
Sidebar demo27 de 260 px (`#0F1623`), logo, ítems de 1.er nivel con ícono Keenicons, grupos expandibles con hijos sangrados, bloque de usuario al pie (avatar, nombre, rol, cerrar sesión). Header 84 px: breadcrumb + título (del ítem activo), fecha, y sólo Asesor el `vm-desk-session-badge`. ≤ 768 px: sidebar como drawer.

## Menú por rol (semilla modelo-dominio §7.6)
- **Admin:** Bienvenida, Dashboard, Seguridad (Usuarios, Roles, Menús, Sesiones), Atención (Puntos de atención), Planes, Catálogos (Estados de usuario, Tipos de atención, Estados de atención, Estados de membresía, Formas de pago).
- **Supervisor:** Bienvenida, Seguridad (Usuarios), Atención (Asignación de asesores, Turnos).
- **Asesor:** Bienvenida, Atención (Atención al socio), Socios.
Insignia ámbar con el número de usuarios pendientes en "Usuarios" (Admin y Supervisor).

## Componentes
| Zona | Componente | Notas |
|---|---|---|
| Sidebar | `SidebarMenuComponent` (alimentado por `MenuService.getMyMenu()` → signal) | estado activo azul `#1F5FD1`, `aria-current="page"` |
| Badge de sesión | **nuevo `vm-desk-session-badge`** | `none` / `active` / `closed` |
| Estados del menú | skeleton oscuro / alerta con "Reintentar" | |

## Estados
carga: 3 barras skeleton · error: "No se pudo cargar el menú" + Reintentar · vacío: no aplica (siempre existe Bienvenida).

## Claves de localización nuevas
`Menu.Welcome`, `Menu.Dashboard`, `Menu.Security`, `Menu.Users`, `Menu.Roles`, `Menu.Menus`, `Menu.UserSessions`, `Menu.Attention`, `Menu.FrontDesks`, `Menu.DeskAssignments`, `Menu.Tickets`, `Menu.MemberService`, `Menu.Members`, `Menu.Plans`, `Menu.Catalogs`, `Menu.UserStatuses`, `Menu.AttentionTypes`, `Menu.AttentionStatuses`, `Menu.MembershipStatuses`, `Menu.PaymentMethods` (es-EC: Bienvenida, Dashboard, Seguridad, Usuarios, Roles, Menús, Sesiones, Atención, Puntos de atención, Asignación de asesores, Turnos, Atención al socio, Socios, Planes, Catálogos, Estados de usuario, Tipos de atención, Estados de atención, Estados de membresía, Formas de pago). Además `Menu.LoadError` = "No se pudo cargar el menú. Verifica tu conexión e intenta de nuevo." / "Could not load the menu."

## Endpoints
`Menu.GetMyMenu` → `ListResultDto<MenuItemDto>`; `TokenAuth.Logout`; `DeskSession.GetMyCurrent` (badge).

## Variantes por rol
Ver "Menú por rol". Íconos sugeridos (Keenicons) en la semilla; el diseño usa equivalentes SVG.
