# Gate G0 segunda pasada

- **Fecha:** 2026-12-04T19:03:56.831Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Segunda pasada del **gate G0** del proyecto Viamatica (`E:\9.4.2 - copia`, sin commitear; usa `git status`/`git diff` + archivos nuevos). En tu primera pasada pediste CAMBIOS REQUERIDOS con 4 bloqueantes. **Nunca imprimas valores de secretos.** IIS Express bloquea `Web.Host/bin`: si compilas Web.Host usa `-o` a `C:\Users\fsuarez\AppData\Local\Temp\claude\s\824942194379\scratchpad\cr2-build`.

## Verifica que quedaron resueltos
1. `Authentication:JwtBearer:SecurityKey` en `Web.Host/appsettings.json` y `appsettings.Development.example.json`: ahora vacío → la API no arranca sin clave real.
2. `AI/prompts/usuario/2026-12-04.md` sin notificaciones de subagentes ni secretos; `AI/scripts/log-user-prompt.mjs` ignora `<task-notification>`; `AI/scripts/_shared.mjs` `redact()` cubre estilo JSON y hex ≥32. Confirma con valores FALSOS. Escanea `AI/`, `docs/`, `.claude/` en busca de secretos reales (compara contra los `appsettings.Development.json` locales sin imprimir valores).
3. `backend/.dockerignore` excluye `**/appsettings.Development.json`, `**/appsettings.Local.json`, `**/.env`.
4. `backend/test/StarterKit.Project.Tests/Users/AdminSeed_Tests.cs` cubre idempotencia, renombre del admin legado (Id, rol, SecurityStamp), contraseña faltante/débil y admin host desactivado; `AdminSeedSettings` (contraseña desde la config del proceso), `CopyToPublishDirectory=Never`, `MultiTenantFact` eliminado.
Y los menores: `frontend/Properties` borrado, `prefer-standalone: warn`, `.npmrc` documentado, coma final en appsettings, `ui-designer.md` con `tools:` acotado, F0-08 en `AI/PLAN-DESARROLLO.md`, tablero actualizado.

## Revisa además lo nuevo de F0-04 (docs del arquitecto)
`docs/requisitos/*`, `docs/arquitectura/*` (incl. `adr/`), `docs/api/contrato-api.md`: coherencia con `prueba-netcore-angular.md`, `AI/PLAN-DESARROLLO.md` y `CLAUDE.md`; que no haya requisitos del enunciado sin REQ; que la matriz de permisos respete "Admin sin Atención ni Socios" (salvo puntos de atención y catálogos, interpretación S-08 pendiente de confirmar por el usuario). Reporta contradicciones como no bloqueantes salvo que sean graves.

## Ejecuta
`dotnet test backend/test/StarterKit.Project.Tests` · `cd frontend && npm run lint && npm run build && npm run test:ci`.

Veredicto con el formato de tu rol.
