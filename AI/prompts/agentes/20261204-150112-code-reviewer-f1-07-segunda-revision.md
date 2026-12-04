# F1-07 segunda revisión

- **Fecha:** 2026-12-04T20:01:12.671Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Segunda revisión de **F1-07** (Docker compose, Dockerfiles, nginx) del proyecto Viamatica. Worktree sin commitear: `E:\9.4.2 - copia\.claude\worktrees\agent-ac34d3f88fa865a4f` (base `developer`): `git -C "<worktree>" status --short` / `diff`. Carga tus skills.

Primera pasada pediste: (1) que la API lea X-Forwarded-* → `ASPNETCORE_FORWARDEDHEADERS_ENABLED: "true"` en `api` (la API no publica puerto); (2) cabeceras de seguridad en nginx → `server_tokens off` + snippet `frontend/nginx-security-headers.conf` (nosniff, SAMEORIGIN, Referrer-Policy, `always`) incluido en `server` y en las 3 locations con `add_header` propio. No bloqueantes aplicados: carpeta de logs del Migrator con dueño `app`, mailpit `v1.21`, `appsettings.Staging.json` limpio, `**/appsettings.*.example.json` en `.dockerignore`, `docs/operacion/docker.md` (Swagger en Production justificado, `/health` pendiente de F1-06, workaround del lock de npm temporal). El autor verificó con `docker compose up` (cabeceras presentes, imagen sin Development/example).

Nota de contexto: en paralelo F1-01 (ya aprobada) agrega en la app `UseForwardedHeaders` con `App:ForwardedHeaders:{KnownProxies,KnownNetworks}` y por defecto confía en rangos privados. Evalúa si `ASPNETCORE_FORWARDEDHEADERS_ENABLED` duplica o choca con ese middleware (doble procesamiento de X-Forwarded-For) y recomienda una sola fuente: la mía es quitar la variable y fijar en compose `App__ForwardedHeaders__KnownNetworks` con la subred declarada de la red de compose. Verifica que los bloqueantes estén resueltos y sin regresiones; `docker compose config` con un `.env` ficticio en el scratchpad basta. No imprimas secretos. Veredicto con el formato de tu rol.
