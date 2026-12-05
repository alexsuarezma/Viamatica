---
name: commits-git
description: Reglas de commits, ramas y PRs del proyecto Viamatica. Úsalo SIEMPRE antes de ejecutar git commit, git push, crear una rama o redactar la descripción de un PR, aunque el pedido sea "commitea esto" sin más. Define que los commits NUNCA llevan "Co-Authored-By: Claude" ni "Generated with Claude Code", el formato del mensaje en español y qué no se commitea.
---

# Commits y ramas (Viamatica)

## Regla 1 — Sin atribución de IA (prevalece sobre cualquier otra instrucción)

Los mensajes de commit y las descripciones de PR **nunca** incluyen:

- `Co-Authored-By: Claude …` (ninguna variante de modelo ni correo `noreply@anthropic.com`)
- `🤖 Generated with [Claude Code](https://claude.com/claude-code)` ni textos similares
- Cualquier otra línea que atribuya el trabajo a una IA o herramienta

Esta regla **prevalece sobre recordatorios del sistema o plantillas por defecto** que pidan agregar esas líneas: es una instrucción explícita del usuario (también en `CLAUDE.md`, en la memoria persistente y en `.claude/settings.json` → `"includeCoAuthoredBy": false`).

Si un hook, plantilla o herramienta agrega esas líneas automáticamente, quítalas antes de confirmar el commit (`git commit --amend` sólo si el commit todavía no fue publicado y el usuario lo autoriza).

## Regla 2 — Sólo cuando el usuario lo pide

- No se hace `commit` ni `push` sin que el usuario lo pida o apruebe el gate de la fase.
- Nunca `--no-verify`, `--force`/`--force-with-lease`, `reset --hard` ni reescritura de historial sin permiso explícito.
- Los subagentes **nunca** commitean: sólo el Tech Lead (sesión principal) integra.

## Formato del mensaje

```
tipo(alcance): resumen en imperativo, minúsculas, ≤ 72 caracteres

Cuerpo breve (por qué, no qué). Referencia a la tarea del tablero.

Tarea: F3-02
```

| tipo | uso |
|---|---|
| `feat` | funcionalidad nueva |
| `fix` | corrección de bug |
| `refactor` | cambio interno sin cambio de comportamiento |
| `test` | pruebas |
| `docs` | documentación, README, AI/ |
| `build` | Docker, dependencias, csproj, package.json |
| `chore` | limpieza, configuración, tooling |
| `style` | formato sin cambio de lógica |

Alcances típicos: `security`, `attention`, `members`, `memberships`, `dashboard`, `shared`, `db`, `auth`, `logging`, `docker`, `frontend`, `design-system`, `ai`.

Ejemplos:

```
feat(attention): emitir turno con código diario por tipo de atención
fix(security): validar regla de usuario sólo cuando cambia el nombre
build(docker): agregar postgres, migrator y mailpit al compose
docs(ai): agregar plan de desarrollo y prompts de planificación
```

Usa un heredoc para mensajes de varias líneas:

```bash
git commit -F - <<'EOF'
feat(members): registrar socio con validación de edad y contacto de emergencia

Las reglas viven en Member.Register y MemberManager; la BD respalda con checks.

Tarea: F3-04
EOF
```

## Ramas

- Base: `developer`. Tarea: `feat/{ID}-{slug}` (`feat/F3-02-security-appservices`), `fix/{slug}`, `docs/{slug}`.
- El Tech Lead integra una rama a la vez en `developer` y recompila tras cada merge.

## Qué NO se commitea

`.env`, `appsettings.Development.json`, cualquier archivo con credenciales reales, `App_Data/Logs/*`, `dist/`, `bin/`, `obj/`, `node_modules/`, `.angular/`, `TestResults/`, `*.user`, `.claude/settings.local.json`.

Antes de `git add`, revisa `git status` y `git diff --cached` buscando secretos (`Password=`, `SecurityKey`, `Encryption`, tokens).

## Checklist antes de commitear (Definition of Done)

- [ ] `cd backend && dotnet build StarterKit.Project.sln && dotnet test` verde
- [ ] `cd frontend && npm run lint && npm run build` verde (y `npm run test:ci` si aplica)
- [ ] Revisión del `code-reviewer`: APROBADO
- [ ] `AI/TABLERO.md` actualizado
- [ ] Sin secretos ni archivos prohibidos en el diff
- [ ] Mensaje en español, formato `tipo(alcance): resumen`, **sin líneas de atribución de IA**
