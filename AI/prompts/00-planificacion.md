# 00 — Sesión de planificación (Tech Lead + equipo de exploración)

Registro de los prompts del usuario y de las decisiones tomadas en la sesión que produjo
[`AI/PLAN-DESARROLLO.md`](../PLAN-DESARROLLO.md). Fecha: 2026-12-04. Herramienta: Claude Code
(sesión principal = Tech Lead, modelo Opus).

## Contexto previo de la misma sesión (diseño con claude-design)

1. *"Mejoremos la interfaz del login, y backoffice del proyecto usemos claude-design"* →
   se creó el canvas **"Rediseño login y backoffice — Viamatica"** (artboards Login y Backoffice).
2. *"Listo, aplícalo"* → se implementó el diseño en `frontend/src/account` y `frontend/src/app/layout|home`.
3. *"Esta dejando mucho espacio en la parte de abajo del login"* → fix `min-vh-100`.
4. *"Mejora el diseño con claude-design de los formularios para crear, editar usuarios y roles; cambia el
   favicon … y el title app a viamatica"* → artboards UserForm / RoleForm, favicon e `index.html`.
5. *"Listo, aplícalo con las reglas de validación de la prueba"* → `UserValidationRules` (backend) +
   `user-validation.ts` / `password-requirements` (frontend) y nuevos diálogos.

## Prompt de planificación

> Analicemos prueba-netcore-angular.md y hagamos una planificación con todo lo que debemos hacer para
> construir sin dejar nada suelto y abordar todos los puntos; son importantes sobre adjuntar los skills y
> prompts usados en caso de que usemos agentes en el desarrollo. Armemos una estructura senior de cómo
> orquestamos agentes, subagentes, planificación, skills que usamos [aquí creemos algunos skills nuestros
> personalizados sobre usar claude-design, que se sigan las convenciones de nuestro proyecto que lo tenemos
> en CLAUDE.md descrito, y skills que digan que usamos un team de agentes que tenga un flujo de trabajo
> adecuado, también alguna skill que defina convenciones para que si un componente es reutilizado en muchas
> partes de la plataforma lo manejemos en un design system, por ejemplo grids, paginaciones, inputs de
> formularios]. Seguir convenciones, buenas prácticas, principios SOLID; aquí ya usamos el patrón DDD y
> Entity Framework. Para los Stored procedures usaremos una estructura que ya había usado en el repo
> "…\san32-invoicing\…\StoredProcedureRepository.cs", adaptémosla acá. Orquestemos un equipo de agentes
> para que se delegue tareas a cada uno con roles específicos en un flujo real de desarrollo.

## Cómo se trabajó (orquestación de la planificación)

| Paso | Agente (tipo) | Encargo |
|---|---|---|
| 1 | 3 × `Explore` en paralelo | (a) inventario del backend; (b) inventario del frontend; (c) `StoredProcedureRepository` de san32 + setups de agentes/skills existentes del usuario |
| 2 | `AskUserQuestion` | Decisiones bloqueantes (ver abajo) |
| 3 | `Plan` (arquitecto) | Modelo de dominio, reglas, SPs, transversales, API, frontend, equipo, skills, backlog por fases, trazabilidad, riesgos |
| 4 | `AskUserQuestion` | Puntos abiertos que dejó el arquitecto |
| 5 | Tech Lead | Consolidó el plan final (`AI/PLAN-DESARROLLO.md`) |

## Decisiones del usuario

| Pregunta | Respuesta |
|---|---|
| ¿Renombrar `backend/`, `frontend/` a `Backend/`, `Frontend/`? | Mantener minúsculas (el README lo explica) |
| Cifrado de contraseña / identificación / correo | Hash PBKDF2 de ABP para la contraseña + AES-256 determinístico para correo e identificación |
| Modelos de los agentes | Mixto por senioridad (Opus arquitecto/reviewer, Sonnet devs/DBA/QA/DevOps/UI, Haiku docs) |
| CLAUDE.md desactualizado e ignorado | Actualizarlo y versionarlo junto con `.claude/agents` y `.claude/skills` |
| ¿Admin excluido de pantallas "SOLO ASESOR"? | Sí, matriz rol→permiso estricta |
| Ajustes del arquitecto al equipo | Aceptados: QA hace Postman/newman; product-analyst fusionado con el arquitecto |
| ¿Pruebas de integración con PostgreSQL real? | Incluir proyecto Testcontainers |
| Limpieza de la plantilla | Proyectos/scripts rotos, auto-registro, usuario `admin/123qwe`, archivos IIS/.NET del front |

## Pedidos adicionales al aprobar

> *"Ok listo, crea skill también para que los commits no vayan con el 'Co-Authored-By: Claude'"*
→ skill `commits-git` + `includeCoAuthoredBy: false` en `.claude/settings.json` + memoria persistente.

> *"Sí, apruebo el plan, empecemos … pero guarda el plan como documentación para el punto de adjunto en una
> carpeta por desarrollo con agentes IA"*
→ este archivo y `AI/PLAN-DESARROLLO.md`.
