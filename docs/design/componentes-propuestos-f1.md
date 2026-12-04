# Componentes vm-* propuestos en F1-09

Además del catálogo del skill `design-system`:

| Componente | Uso | API sugerida | Pantallas |
|---|---|---|---|
| `vm-desk-session-badge` | Estado de sesión de punto del Asesor en el header | `[state]: 'none'\|'active'\|'closed'`, `[deskName]`, `[elapsed]` | Shell, Welcome, Attention, Members |
| `vm-stepper` | Pasos numerados con hecho/actual/pendiente | `[steps]`, `[current]` | Attention |
| `vm-ticket-code` | Código de turno destacado (monoespaciada, role="status") | `[code]`, `size: 'md'\|'lg'` | Tickets, Attention |
| `vm-option-card` | Tarjeta seleccionable tipo radio (tipo de atención, plan) | `[value]`, `[selected]`, slots título/detalle | Tickets, Attention |
| `vm-desk-card` | Tarjeta de punto con cupo, sesión y ranuras de asesor | `[desk]`, `(assign)`, `(unassign)`, `(forceClose)` | DeskAssignment |
| `vm-catalog-page` | Página CRUD de catálogo parametrizada. **Va al design system** (decisión del usuario, 2026-12-04) | título, permiso, tipo de clave, servicio | Catalogs (5 rutas) |

Notas: `vm-import-result` y `vm-file-upload` ya existen en el catálogo; el diseño define sus estados (inicial, seleccionado, procesando, resultado, rechazo). `vm-chart` debe soportar barras agrupadas y horizontales con `aria-label` y tabla equivalente.
