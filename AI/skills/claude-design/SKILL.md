---
name: claude-design
description: Cómo diseñar pantallas del proyecto Viamatica en Claude Design (canvas de artifacts) antes de implementarlas, y cómo pasar el diseño a código. Úsalo siempre que se vaya a crear o rediseñar una pantalla, modal, formulario o flujo de UI, cuando el usuario diga "diseña", "maqueta", "mockup", "claude-design", y también cuando un frontend-developer vaya a implementar una pantalla (para leer el handoff y hacer el chequeo de fidelidad).
---

# Claude Design en Viamatica

**Regla:** ninguna pantalla nueva se codifica sin un diseño aprobado por el usuario en el canvas.

## Canvas del proyecto

- Artifact: **"Rediseño login y backoffice — Viamatica"** — slug `d037ecba-14a1-46ba-b183-9cfe898dc793`.
- Artboards existentes: `Main` (Login), `Backoffice` (Bienvenida), `UserForm`, `RoleForm`.
- Un **artboard por pantalla** (`{Modulo}{Pantalla}.dc.html`, p. ej. `AttentionQueue.dc.html`) registrado en `project/canvas.json`. Los modales/formularios interactivos pueden ir como "play" (prototipo navegable).
- Antes de tocar el canvas: llama a `guide` (topic `design`) del servidor `claude-artifacts`, lee el canvas con `read_file`/`list_files` y republica con `publish_files` en modo **patch** usando el `base_version` vigente. Nunca crees un canvas nuevo para el mismo producto.

## Tokens (iguales a los del código)

| Token | Valor | Uso |
|---|---|---|
| Primario | `#1F5FD1` (activo `#174BA8`, light `#E6EEFB`) | botones, links, estado activo |
| Sidebar / oscuro | `#0F1623` | menú lateral, panel de marca |
| Acento | `#5EEAD4` | detalles sobre fondo oscuro |
| Fondo app | `#F4F6F9` | fondo del backoffice |
| Éxito / Advertencia / Peligro | paleta Metronic (`success`, `warning`, `danger`) | badges y mensajes |
| Fuente | Inter | todo |
| Íconos | Keenicons `ki-outline ki-*` | todo |
| Radio | 0.625rem tarjetas, 0.475rem inputs | |

Layout backoffice = Metronic 8 demo27: sidebar 270px, header 84px, título del header sale del menú (las pantallas no repiten `<h1>`).

## Qué debe tener cada diseño

1. **Datos reales del dominio** (códigos de turno `INS0007`, estados ACT/PEN, planes reales) en español es-EC.
2. **Todos los estados**: vacío, cargando, error del servidor, validación de campos (mensaje bajo el campo), éxito (toast), sin permiso.
3. **Variantes por rol** cuando la pantalla cambia según Admin / Supervisor / Asesor.
4. **Responsive**: escritorio (1440) y al menos una vista angosta (≤ 768).
5. **Accesibilidad**: contraste AA, foco visible, labels en inputs, botones con texto o `aria-label`.
6. **Componentes del design system** (`vm-data-grid`, `vm-form-field`, `vm-status-badge`, `vm-stat-card`…; ver skill `design-system`). Si la pantalla necesita un patrón nuevo reutilizable, diséñalo como componente y márcalo "nuevo vm-*".

## Flujo

1. Leer el REQ (`docs/requisitos/criterios-aceptacion.md`) y el contrato de API de la pantalla.
2. Diseñar el/los artboards → publicar → devolver links `…#artboard-{Nombre}` / `…#play-{Nombre}`.
3. **El Tech Lead pide aprobación al usuario.** Cambios pedidos → iterar.
4. Escribir el handoff `docs/design/pantallas/{modulo}-{pantalla}.md` (plantilla abajo).
5. Implementación por `frontend-developer`.
6. **Chequeo de fidelidad** (ui-designer): comparar la pantalla implementada con el artboard y listar diferencias.

## Plantilla de handoff

```markdown
# {Pantalla} — handoff
Artboard: https://claude.ai/artifact/…#artboard-{Nombre} · Aprobado: {fecha}
REQ: REQ-xx, REQ-yy · Ruta: /app/{modulo}/{recurso} · Permiso: Pages.{Modulo}.{Recurso}

## Layout
(estructura por zonas: toolbar, filtros, grid, panel lateral…)

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Grid | vm-data-grid | columnas: …; acciones: editar, cambiar estado |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|

## Estados
vacío: … · carga: … · error: … · éxito: …

## Claves de localización nuevas
| Clave | es-EC | en |

## Endpoints
| Acción | AppService.Método | DTO |

## Variantes por rol
```

## Chequeo de fidelidad (checklist)

- [ ] Espaciados, tipografía y colores = tokens
- [ ] Mismos componentes `vm-*` y misma jerarquía de acciones (primaria a la derecha)
- [ ] Estados vacío/carga/error presentes
- [ ] Textos iguales al diseño (vía `l('Clave')`)
- [ ] Responsive y foco de teclado
