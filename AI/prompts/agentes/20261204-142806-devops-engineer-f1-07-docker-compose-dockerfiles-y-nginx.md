# F1-07 Docker compose, Dockerfiles y nginx

- **Fecha:** 2026-12-04T19:28:06.254Z
- **Agente:** `devops-engineer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F1-07** (Fase 1) del proyecto Viamatica. Trabajas en un **worktree aislado** (base `developer`). No hagas commit ni push: deja los cambios y reporta la ruta del worktree. Lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` (§4 y F1-07), `docs/operacion/configuracion.md`, `.env.example`, y carga `convenciones-proyecto`, `seguridad-y-logging`. Nunca imprimas secretos.

Otras tareas de la Fase 1 corren en paralelo y agregarán: Serilog (logs en `App_Data/Logs`), JWE (`Authentication__JwtBearer__EncryptionKey`), cifrado (`Encryption__Key`), funciones SQL embebidas desde `backend/db/StoreProcedure` y un endpoint `/health` (F1-06). Diseña el compose para todo eso aunque algunas piezas aún no existan (ej. el healthcheck de la API puede usar `/health` y, si aún no existe, documenta el fallback temporal).

## Qué hacer
- `docker-compose.yml` en la **raíz**: servicios
  - `postgres` (postgres:16, volumen nombrado, healthcheck `pg_isready`, `TZ`/`PGTZ` America/Guayaquil),
  - `migrator` (build `backend/src/StarterKit.Project.Migrator/Dockerfile`, `depends_on: postgres: service_healthy`, corre `-q` y termina),
  - `api` (Web.Host, `depends_on: migrator: service_completed_successfully`, healthcheck HTTP, volumen para logs),
  - `web` (frontend con nginx, `depends_on: api: service_healthy`, puerto 4200→80),
  - `mailpit` (axllent/mailpit, UI 8025, SMTP 1025).
  Todas las variables desde `.env` (sin valores por defecto inseguros: falla si faltan con `${VAR:?mensaje}`), `ASPNETCORE_ENVIRONMENT`/`DOTNET_ENVIRONMENT=Production` explícitos en api y migrator (el Migrator asume Development si faltan), `TZ=America/Guayaquil` en todos.
- Dockerfiles multi-stage .NET 8 para Web.Host y Migrator (contexto `backend/`, copia `db/` para los `.sql` embebidos, `dotnet publish -c Release`, imagen `aspnet:8.0` / `runtime:8.0`, usuario no root `app`, puerto 8080, sin `appsettings.Development.json` — ya están excluidos en `backend/.dockerignore` y con `CopyToPublishDirectory=Never`; verifícalo en la imagen). Revisa/reutiliza los Dockerfiles existentes si los hay.
- `frontend/Dockerfile` (ya existe con `npm ci`; revísalo): build Angular producción + `nginx:alpine` con `frontend/nginx.conf`: SPA fallback a `index.html`, gzip, cache de assets, y **proxy** a `api:8080` para `/api`, `/AbpUserConfiguration`, `/swagger`, `/health` y `/signalr` (websocket: `Upgrade`/`Connection`). El frontend en Docker debe usar el **mismo origen**: revisa cómo el front obtiene `remoteServiceBaseUrl` (`assets/appconfig.*.json`) y crea `appconfig.production.json` (o el mecanismo que exista) con base vacía/relativa para que todo pase por nginx — si requiere tocar código del front más allá de configuración, repórtalo.
- `.env.example` (raíz): ajusta para compose (`POSTGRES_*`, cadena de conexión hacia `postgres`, URLs `http://localhost:4200`, SMTP hacia `mailpit:1025`), placeholders sin valores reales.
- `.gitattributes` si hace falta para que los `.sh` tengan LF.
- Documenta en `docs/operacion/docker.md`: requisitos, `cp .env.example .env`, cómo generar claves, `docker compose up -d --build`, URLs (web 4200, swagger vía 4200/swagger, mailpit 8025), logs, reset de BD.

## Verificación
- `docker compose config` válido con un `.env` de prueba (créalo en el worktree con valores **ficticios generados**, no lo agregues).
- Si Docker está disponible: `docker compose up -d --build`, espera a que `api` esté healthy (o explica por qué no, p. ej. `/health` todavía no existe), `curl http://localhost:4200/` → 200, `curl http://localhost:4200/swagger/index.html` → 200, login de `administrador01` vía `http://localhost:4200/api/TokenAuth/Authenticate` usando el `App__AdminPassword` de tu `.env` de prueba. Luego `docker compose down -v`. Usa puertos que no choquen con el IIS Express del usuario (44311) ni con PostgreSQL local (si 5432 está ocupado, no publiques el puerto de postgres o usa 5433).
- Si Docker no está disponible, repórtalo como BLOCKED parcial con todo lo demás listo.

Reporte con el formato de tu rol.
