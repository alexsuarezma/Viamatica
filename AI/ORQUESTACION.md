# Orquestación del equipo de agentes

Cómo se organizó el desarrollo con IA de este proyecto. El detalle operativo vive en el skill
[`equipo-agentes`](../.claude/skills/equipo-agentes/SKILL.md); el plan completo en [PLAN-DESARROLLO.md](PLAN-DESARROLLO.md).

## Estructura (senioridad)

```mermaid
flowchart TD
    U[Usuario — Product Owner<br/>aprueba diseños, gates y commits] --> TL
    TL[Tech Lead — sesión principal · Opus<br/>planifica, delega, integra, tablero]
    TL --> AR[solution-architect · Opus<br/>requisitos, dominio, ADRs, contrato API]
    TL --> CR[code-reviewer · Opus<br/>gate de calidad, solo lectura]
    TL --> UX[ui-designer · Sonnet<br/>Claude Design + handoffs]
    TL --> BE[backend-developer ×1-3 · Sonnet]
    TL --> DB[database-engineer · Sonnet<br/>dueño único de EF/migraciones/SQL]
    TL --> FE[frontend-developer ×1-3 · Sonnet<br/>uno es dueño de proxies]
    TL --> QA[qa-engineer · Sonnet<br/>xUnit, Testcontainers, Postman]
    TL --> DO[devops-engineer · Sonnet<br/>Docker, secretos, smoke]
    TL --> DW[docs-writer · Haiku<br/>READMEs]
```

Los subagentes no pueden lanzar otros subagentes: **toda delegación e integración pasa por el Tech Lead**.

## Ciclo de una tarea

```mermaid
sequenceDiagram
    participant TL as Tech Lead
    participant A as Agente ejecutor
    participant CR as code-reviewer
    participant U as Usuario
    TL->>TL: Tablero → En curso
    TL->>A: Encargo (ID, REQ, archivos permitidos, DoD, formato de reporte)
    Note over TL,A: hook PreToolUse registra el prompt en AI/prompts/agentes/
    A-->>TL: Reporte de handoff (DONE/PARTIAL/BLOCKED, archivos, contratos, verificación)
    TL->>CR: Revisar diff
    CR-->>TL: APROBADO / CAMBIOS REQUERIDOS
    alt cambios
        TL->>A: Hallazgos archivo:línea
    end
    TL->>TL: Integra (una rama a la vez) + build
    TL->>U: Gate de fase → aprobación de commit/push
```

## Fases

| Fase | Contenido | Paralelismo |
|---|---|---|
| F0 Fundaciones | CLAUDE.md, agentes/skills/hooks, requisitos y ADRs, secretos, limpieza | AR ∥ DO→BE→DB ∥ FE |
| F1 Transversales | Serilog, JWE, cifrado, ejecutor de SP, Docker, base del design system, diseños | BE ∥ DB ∥ DO ∥ FE ∥ UX |
| F2 Dominio | Entidades, managers, configuraciones EF, migración, seeds, SQL, Testcontainers | BE ∥ DB |
| F3 AppServices | Security, Attention, Members, Memberships, Dashboard, NSwag, Postman | BE×3 en worktrees |
| F4 Pantallas | Shell + 8 pantallas con diseño aprobado | FE×3 |
| F5 Import + Dashboard | MiniExcel, modales, SP del dashboard, gráficos | BE ∥ FE ∥ DB |
| F6 Entrega | Smoke, Postman final, READMEs, revisión de seguridad, aceptación | QA ∥ DW ∥ CR |

## Skills del proyecto

| Skill | Para qué |
|---|---|
| [claude-design](../.claude/skills/claude-design/SKILL.md) | Diseñar en el canvas antes de codificar; handoff y fidelidad |
| [convenciones-proyecto](../.claude/skills/convenciones-proyecto/SKILL.md) | Recetas backend/frontend y lista de "nunca" |
| [equipo-agentes](../.claude/skills/equipo-agentes/SKILL.md) | Roster, ciclo, gates, dueños de archivos, DoD |
| [design-system](../.claude/skills/design-system/SKILL.md) | Componentes `vm-*`, regla de promoción, zoneless |
| [ddd-backend](../.claude/skills/ddd-backend/SKILL.md) | Agregados, VO, managers, AppServices delgados, SOLID |
| [stored-procedures](../.claude/skills/stored-procedures/SKILL.md) | Funciones PostgreSQL, ejecutor, despliegue, pruebas |
| [seguridad-y-logging](../.claude/skills/seguridad-y-logging/SKILL.md) | Hash/cifrado, JWE, secretos, Serilog |
| [carga-masiva](../.claude/skills/carga-masiva/SKILL.md) | Importación xlsx/csv por fila |
| [qa-postman](../.claude/skills/qa-postman/SKILL.md) | REQ → pruebas, Postman/newman, reportes |
| [commits-git](../.claude/skills/commits-git/SKILL.md) | Commits en español, sin atribución de IA |

## Trazabilidad de prompts

- `AI/prompts/00-planificacion.md` — sesión de planificación y decisiones.
- `AI/prompts/usuario/` — cada prompt del usuario (hook `UserPromptSubmit`).
- `AI/prompts/agentes/` — cada encargo a un subagente (hook `PreToolUse` sobre `Agent`).
- `AI/prompts/registro.jsonl` — registro cronológico; `INDICE.md` se genera con `node AI/scripts/sync-ai-folder.mjs`.
