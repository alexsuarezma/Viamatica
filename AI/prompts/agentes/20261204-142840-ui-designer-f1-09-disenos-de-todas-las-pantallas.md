# F1-09 diseños de todas las pantallas

- **Fecha:** 2026-12-04T19:28:40.794Z
- **Agente:** `ui-designer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F1-09** (Fase 1) del proyecto Viamatica: diseñar en Claude Design todas las pantallas nuevas antes de implementarlas. Repo `E:\9.4.2 - copia` (sólo lectura salvo `docs/design/`). Carga los skills `claude-design` y `design-system` y lee: `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §6, `docs/requisitos/criterios-aceptacion.md` (REQ UI-xx y C-xx), `docs/requisitos/supuestos.md` (incluye las decisiones del usuario al final), `docs/api/contrato-api.md` y `docs/arquitectura/modelo-dominio.md`.

Canvas existente: **"Rediseño login y backoffice — Viamatica"**, slug `d037ecba-14a1-46ba-b183-9cfe898dc793`. Llama a `mcp__claude-artifacts__guide` (topic `design`, y `pages` antes de publicar), lee el estado actual con `get_artifact`/`list_files`/`read_file` y **republica con `publish_files` en modo patch** usando el `base_version` vigente. Prepara los archivos `.dc.html` en `C:\Users\fsuarez\AppData\Local\Temp\claude\s\824942194379\scratchpad\design-f1\` (puedes descargar los existentes ahí). Respeta el estilo de los artboards ya aprobados (Main, Backoffice, UserForm, RoleForm): Metronic demo27, Inter, Keenicons, tokens del skill.

## Pantallas (un artboard por pantalla, con estados vacío/carga/error/validación/éxito y variantes por rol cuando aplique; datos de ejemplo realistas en es-EC)
1. `AccountForgot` — recuperar contraseña (pedir correo → mensaje neutro "si el correo existe…") y `AccountReset` (nueva contraseña + confirmación con `vm-password-requirements`, enlace expirado).
2. `Welcome` — bienvenida por rol: datos del usuario, turnos atendidos hoy (Admin total / Supervisor los suyos / Asesor los suyos), y para Supervisor la lista de sus usuarios pendientes de aprobación. Ajusta el artboard `Backoffice` existente o crea uno nuevo con variantes.
3. `Dashboard` (Admin) — filtro de rango de fechas, KPIs (sesión activa, sin sesión, bloqueados, pendientes, inactivos), gráficos por punto de atención (turnos emitidos/atendidos), tablas de asesores y supervisores.
4. `Users` — grid con filtros y estado (`vm-status-badge` ACT/PEN/REC/INA/BLO), acciones (editar, cambiar estado, aprobar/rechazar, desbloquear), botón carga masiva → modal `UserImport` (subir xlsx/csv, descargar plantilla, resultado por fila). Variante Supervisor (sólo sus usuarios, creados quedan PEN).
5. `FrontDesks` (Admin) — CRUD de puntos de atención.
6. `DeskAssignment` (Supervisor) — tablero de puntos con hasta 2 asesores activos por punto, asignar/desasignar, error al intentar un 3.º.
7. `Tickets` (Supervisor) — emitir turno (tipo + punto) mostrando el código generado grande (`INS0007`), tablero del día por estado.
8. `Attention` (Asesor) — flujo por pasos: abrir sesión en el punto (conflicto si otro usuario ya está), cola de turnos y tomar turno, buscar socio por identificación o registrarlo (formulario con validaciones: identificación 10–13 dígitos, celular 09XXXXXXXX, edad ≥ 16, dirección 15–120, contacto de emergencia ≠ celular), panel del proceso (INS inscripción, PAG pago, CPL cambio de plan, CFP cambio de forma de pago, CAN cancelación) con "agregar otro proceso", finalizar o "no se presentó". Incluye el badge de sesión de punto en el header.
9. `Members` (Asesor) — grid, editar, estado, historial (membresías, pagos, cambios de forma de pago con quién/cuándo), carga masiva.
10. `Plans` (Admin) — planes con beneficios (CRUD) y catálogos (formas de pago, estados) con un patrón común.
11. Menú lateral por rol (Admin / Supervisor / Asesor) — puede ir como variantes del shell.

Para cada pantalla escribe el handoff `docs/design/pantallas/{modulo}-{pantalla}.md` con la plantilla del skill `claude-design` (artboard link, REQ, ruta, permiso, layout, componentes `vm-*`, campos y validaciones, estados, claves de localización nuevas, endpoints del contrato, variantes por rol). Lista al final de tu reporte los componentes `vm-*` nuevos que necesites además del catálogo del skill.

No des nada por aprobado: devuelve los links (`https://claude.ai/artifact/<slug>#artboard-{Nombre}`) para que el Tech Lead pida la aprobación al usuario. Reporte con el formato de tu rol.
