# F1-07 Docker compose, Dockerfiles y nginx

- **Fecha:** 2026-12-04T19:43:33.213Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Revisa la tarea **F1-07** (docker-compose en la raíz, Dockerfiles de Web.Host/Migrator/frontend, nginx, `.env.example`) del proyecto Viamatica. Cambios **sin commitear** en el worktree `E:\9.4.2 - copia\.claude\worktrees\agent-ac34d3f88fa865a4f` (rama `worktree-agent-ac34d3f88fa865a4f`, base `developer`): `git -C "<worktree>" status --short` / `diff` + archivos nuevos. Carga tus skills (`seguridad-y-logging`, `convenciones-proyecto`); lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` (§4 y F1-07) y `docs/operacion/configuracion.md`.

Resumen del autor: compose con postgres:16 (healthcheck, sin puerto publicado) → migrator (`service_completed_successfully`) → api (healthcheck en `${API_HEALTH_PATH:-/health}`, volumen `apilogs`, `Kestrel__Endpoints__Http__Url=http://+:8080`, usuario no root) → web (nginx, mismo origen, proxy de /api, /AbpUserConfiguration, /swagger, /health, /signalr con websocket, body 6 MB) → mailpit (UI 8025). Variables obligatorias con `${VAR:?}`; `ASPNETCORE_ENVIRONMENT/DOTNET_ENVIRONMENT=Production` explícitos; TZ America/Guayaquil. Migrator sobre `aspnet:8.0` (runtime:8.0 falla por Microsoft.AspNetCore.App). `frontend/Dockerfile` en `node:20-bookworm-slim` con instalación extra de binarios linux-x64 (rollup/esbuild/lmdb/msgpackr) porque el lock es de Windows. `appconfig.production.json` con URLs vacías (mismo origen). Borrados `fast-nginx-default.conf` y `appconfig.container.json`. `.gitattributes` LF para sh/Dockerfile/conf/compose. Verificado con docker compose up: web 200, swagger 200, login 200, imagen sin `appsettings.Development.json`.

Foco: secretos (nada real versionado, `.env` ignorado, sin defaults inseguros, nada de Development en imágenes), usuario no root, healthchecks y orden de arranque, cabeceras de nginx (X-Forwarded-For/Proto para que la API vea la IP real; seguridad básica: `server_tokens off`, X-Content-Type-Options, etc.), websocket de SignalR, que `/swagger` expuesto en Production sea una decisión consciente, robustez del workaround del lock de npm (¿mejor regenerar el lock?), que el Migrator corra seed + funciones SQL embebidas (`backend/db` copiado), TZ. Sin Docker real no hace falta re-ejecutar; con `docker compose config` basta si hay un `.env` de prueba (créalo en el scratchpad con valores ficticios, no en el repo).

No imprimas secretos. Veredicto con el formato de tu rol.
