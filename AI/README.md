# Uso de IA en el proyecto

Esta carpeta es el entregable "skills y prompts usados" de la prueba técnica. Reúne el plan, el tablero, los prompts y la configuración de los agentes con los que se desarrolló el proyecto.

## Herramientas

| Etapa | Herramienta | Modelo |
|---|---|---|
| Diseño de pantallas (canvas "Rediseño login y backoffice — Viamatica") | Claude Design | — |
| Planificación, F0 y F1 | Claude Code | Opus (Tech Lead y revisión), Sonnet (ejecutores), Haiku (docs) |
| F2 a F6 | Kiro CLI | Claude Opus 5.5, esfuerzo medio |

## Cómo se organizó

- La sesión principal hace de **Tech Lead**: planifica, delega, integra, actualiza el tablero y pide la aprobación del usuario en cada gate (G0 a G6).
- En F0 y F1 trabajó el equipo completo de 9 roles (`agents/`), con ejecutores en paralelo en worktrees de git y revisiones de código por tarea. El organigrama y los gates están en [ORQUESTACION.md](ORQUESTACION.md).
- Desde F2, a pedido del usuario, el equipo se redujo. El Tech Lead implementa con el rol que toca (backend, base de datos, frontend), lanza subagentes sólo para trabajo paralelo independiente (por ejemplo F2-04 y F2-05, las pantallas de F4, la importación y el dashboard de F5) y usa un único revisor por tarea.
- También a pedido del usuario se redujeron las pruebas: tests sólo para reglas nuevas dentro de cada tarea y verificación de integración al cerrar fase.
- Cada fase se integró en una rama local `feat/Fx-…` y se fusionó en `developer` con `--no-ff` al aprobarse el gate. Los commits no llevan atribución de IA y nada se publica sin aprobación del usuario.

## Contenido

| Ruta | Qué es |
|---|---|
| [PLAN-DESARROLLO.md](PLAN-DESARROLLO.md) | Plan aprobado: fases, tareas, gates y Definition of Done |
| [TABLERO.md](TABLERO.md) | Estado de cada tarea con su evidencia y bitácora de decisiones |
| [ORQUESTACION.md](ORQUESTACION.md) | Roles, flujo de trabajo y dueños de archivos |
| [agents/](agents/) | Definición de los 9 roles (copia de `.claude/agents/`) |
| [skills/](skills/) | Skills del proyecto (copia de `.claude/skills/`) |
| [settings.json](settings.json) | Configuración de Claude Code: hooks de registro de prompts y commits sin atribución |
| [prompts/00-planificacion.md](prompts/00-planificacion.md) | Prompts y decisiones de la sesión de planificación |
| [prompts/usuario/](prompts/usuario/) | Prompts del usuario por día |
| [prompts/agentes/](prompts/agentes/) | Encargos a subagentes registrados automáticamente en F0 y F1 |
| [prompts/INDICE.md](prompts/INDICE.md) | Índice generado de prompts y encargos |
| [scripts/](scripts/) | Hooks de registro y `sync-ai-folder.mjs` |

## Skills

| Skill | Para qué |
|---|---|
| `convenciones-proyecto` | Estructura `{Modulo}/{Recurso}`, nombres, permisos y menú |
| `ddd-backend` | Entidades, value objects, managers y AppServices sobre ABP |
| `stored-procedures` | Funciones PostgreSQL versionadas y su consumo vía puertos |
| `seguridad-y-logging` | Cifrado de campos, JWE, sesiones y Serilog sin datos sensibles |
| `design-system` | Componentes `vm-*` del frontend |
| `claude-design` | Diseño y aprobación de pantallas antes de codificar |
| `carga-masiva` | Importación de Excel con MiniExcel |
| `qa-postman` | Colección Postman y ejecución con newman |
| `equipo-agentes` | Flujo de fases, gates, modo ahorro y Definition of Done |
| `commits-git` | Formato de commits y ramas |

## Registro de prompts

En Claude Code los prompts se registraban solos con los hooks de `settings.json` (`registro.jsonl`, `agentes/`). Kiro CLI no ejecuta esos hooks, así que desde F2 los prompts del usuario se anotaron a mano en `prompts/usuario/` y las decisiones en la bitácora del tablero.

Para regenerar las copias y el índice:

```bash
node AI/scripts/sync-ai-folder.mjs
```
