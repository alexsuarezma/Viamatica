---
name: equipo-agentes
description: Flujo de trabajo del equipo de agentes IA del proyecto Viamatica (Tech Lead + 9 roles). Úsalo siempre que vayas a planificar, delegar o integrar trabajo con subagentes, abrir o cerrar una fase/gate, actualizar AI/TABLERO.md, decidir quién es dueño de un archivo, o redactar el reporte de handoff de una tarea.
---

# Equipo de agentes — cómo trabajamos

## Roster y senioridad

```
                    Usuario (Product Owner — aprueba gates, diseños y commits)
                                        │
                     Tech Lead = sesión principal (Opus)
          planifica · delega · integra (merge) · gestiona el tablero
                                        │
   ┌───────────── Senior (Opus) ─────────────┐
   solution-architect            code-reviewer (gate)
   ┌───────────── Ejecutores (Sonnet) ───────────────────────────────────────────┐
   ui-designer  backend-developer×1-3  database-engineer  frontend-developer×1-3
   qa-engineer  devops-engineer
   ┌───────────── Soporte (Haiku) ─┐
   docs-writer
```

Los subagentes **no pueden lanzar otros subagentes**: toda delegación pasa por el Tech Lead.

| Agente | Escribe en | No toca |
|---|---|---|
| solution-architect | `docs/`, `CLAUDE.md` | código |
| ui-designer | canvas Claude Design, `docs/design/` | código |
| backend-developer | `backend/src` (Core, Application, Web.*) | `EntityFrameworkCore/`, `db/`, `frontend/` |
| database-engineer | `EntityFrameworkCore/`, `backend/db/` | reglas de negocio |
| frontend-developer | `frontend/src` | `service-proxies.ts` (salvo dueño de proxies) |
| qa-engineer | `backend/test`, `postman/`, `docs/qa/` | código de producción |
| devops-engineer | compose, Dockerfiles, nginx, `.env.example`, `.gitignore`, `scripts/` | lógica |
| code-reviewer | nada (sólo veredicto) | todo |
| docs-writer | `*.md` | código |

## Modo ahorro (vigente desde 2026-12-04, pedido del usuario: gastar la mitad)

- **Máximo 2 agentes ejecutores en paralelo.** Se agrupan tareas afines en un solo encargo (p. ej. toda la Fase 2 de dominio = 1 BE + 1 DB).
- **Modelos:** todos los roles en Sonnet salvo `docs-writer` (Haiku). Opus queda sólo para la sesión principal y para la revisión de seguridad final (F6-05).
- **Una sola revisión del `code-reviewer` por tarea.** Las correcciones las verifica el Tech Lead con build/tests y un vistazo al diff de los hallazgos; sólo hay segunda revisión si un bloqueante era de seguridad y el arreglo no es trivial.
- **QA dentro de la tarea:** cada desarrollador escribe sus tests; el `qa-engineer` entra en el gate de fase (aceptación, Postman) y no por tarea.
- **Encargos cortos:** el prompt referencia secciones del plan y de los handoffs en vez de copiarlas; el reporte de handoff se limita a la plantilla (sin volcar logs ni código).
- **Sin verificación duplicada:** si el agente ya corrió build/tests/smoke y reportó los números, el Tech Lead sólo re-ejecuta build+tests tras integrar.

## Ciclo de una tarea

1. **Tablero**: el Tech Lead mueve la tarea a "En curso" en `AI/TABLERO.md` (ID, dueño, rama).
2. **Encargo** (prompt al agente): ID de tarea, objetivo, REQ cubiertos, archivos/carpetas permitidos, contratos de entrada (DTO, endpoint, diseño), Definition of Done, formato de reporte. El prompt queda registrado por el hook en `AI/prompts/agentes/`.
3. **Ejecución**: en paralelo sólo si no hay archivos compartidos → `isolation: "worktree"`, rama `feat/{ID}-{slug}`.
4. **Reporte de handoff** (abajo).
5. **Revisión**: `code-reviewer` sobre el diff → APROBADO / CAMBIOS REQUERIDOS (si cambios: vuelve al mismo agente con los hallazgos).
6. **Integración**: el Tech Lead mergea a `developer` **una rama a la vez** y recompila (`dotnet build`, `npm run build`).
7. **Tablero**: "Hecho" con evidencia (comando + resultado).

## Archivos con dueño único (hotspots)

| Archivo | Dueño | Regla |
|---|---|---|
| `Migrations/*`, `ProjectDbContextModelSnapshot.cs` | database-engineer | una migración por tarea, en serie |
| `PermissionNames.cs`, `ProjectAuthorizationProvider.cs`, `RolePermissionMatrix.cs` | F2-01 los crea completos | después sólo se agregan nodos con tarea explícita |
| `MenuCreator.cs` | database-engineer | |
| `Project.xml`, `Project-es-EC.xml` | quien tenga la tarea | sólo dentro del bloque `<!-- {Modulo} -->`, siempre ambos |
| `service-proxies.ts`, `service-proxy.module.ts` | frontend "dueño de proxies" | NSwag con el API arriba |
| `app-routing.module.ts`, `root.module.ts` | frontend del shell (F4-01) | |
| `docker-compose.yml`, `.env.example` | devops-engineer | |

## Fases y gates

F0 Fundaciones → F1 Transversales → F2 Dominio/BD → F3 AppServices → F4 Pantallas → F5 Carga masiva + Dashboard → F6 Entrega (detalle en `AI/PLAN-DESARROLLO.md`).

**Gate de fase** (todas las condiciones):
1. Build + tests + lint verdes.
2. code-reviewer APROBADO en todas las tareas de la fase.
3. QA valida los REQ de la fase (`docs/qa/fase-N.md`).
4. **El usuario aprueba** → recién entonces commit/push (skill `commits-git`).

## Plantilla de reporte de handoff

```
## Resultado {TaskId} — Estado: DONE | PARTIAL | BLOCKED
Rama/worktree: feat/F3-02-security
Archivos tocados: (lista)
Contratos cambiados: DTO / endpoint / permiso / migración / función SQL / clave de localización
¿Requiere regenerar NSwag?: sí/no
Necesito de otro rol: (quién y qué)
Verificación ejecutada: `dotnet test` → 84/84 OK
Pendientes / riesgos: …
```

## Definition of Done (toda tarea)

- [ ] Cumple los REQ indicados (con test cuando es regla)
- [ ] Convenciones (skill `convenciones-proyecto`) y design system respetados
- [ ] Sin secretos ni datos sensibles en logs
- [ ] Build/test/lint verdes
- [ ] Contrato de API y tablero actualizados
- [ ] Reviewer APROBADO

## Escalamiento

- Ambigüedad de negocio → solution-architect propone supuesto → Tech Lead lo confirma con el usuario si cambia el alcance.
- Conflicto en archivo hotspot → se detiene la tarea paralela y se serializa.
- 2 rondas de CAMBIOS REQUERIDOS sin resolver → el Tech Lead toma la tarea o la re-divide.
- Fallo de entorno (Docker, Postgres, API caída para NSwag) → BLOCKED con el error exacto.

## Registro de prompts (entregable "skills y prompts usados")

- Hooks en `.claude/settings.json`: cada `Agent` lanzado → `AI/prompts/agentes/{fecha}-{agente}-{desc}.md` + `AI/prompts/registro.jsonl`; cada prompt del usuario → `AI/prompts/usuario/{fecha}.md`.
- Al cerrar cada fase: `node AI/scripts/sync-ai-folder.mjs` copia `.claude/agents` y `.claude/skills` a `AI/agents` y `AI/skills`.
