# Despliegue con Docker

Stack completo con `docker compose`: PostgreSQL, Migrator (migraciones + seed + funciones SQL), API, web (nginx) y Mailpit.

## Requisitos

- Docker Engine 20.10+ con Docker Compose v2 (`docker compose`).
- Puertos libres en el host: `4200` (web) y `8025` (Mailpit). Son configurables con `WEB_PORT` y `MAILPIT_UI_PORT` en `.env`.
- PostgreSQL y SMTP no se publican en el host (solo red interna de compose).

## Arranque

```bash
cp .env.example .env          # editar y reemplazar todos los placeholders <...>
docker compose up -d --build
docker compose ps             # api debe quedar "healthy"; migrator "exited (0)"
```

Orden de arranque: `postgres` (healthcheck `pg_isready`) -> `migrator` (corre `-q` y termina; `service_completed_successfully`) -> `api` (healthcheck HTTP) -> `web`. `mailpit` arranca junto a la API.

Si falta una variable obligatoria, `docker compose` aborta e indica cuál (`${VAR:?...}`).

## Generar claves

```bash
openssl rand -base64 32       # Authentication__JwtBearer__SecurityKey
openssl rand -base64 32       # Authentication__JwtBearer__EncryptionKey (32 bytes exactos)
openssl rand -base64 32       # Encryption__Key (AES-256; perderla = perder correo e identificación cifrados)
openssl rand -hex 16          # App__PassPhrase
```

`App__AdminPassword`: 10-30 caracteres con mayúscula, minúscula, dígito y carácter especial. Es la contraseña inicial de `administrador01` (solo se usa al crear el usuario). La contraseña de PostgreSQL debe repetirse en `ConnectionStrings__Default`; evite `;` y `=` en ella.

## URLs

| Qué | URL |
|---|---|
| Aplicación | http://localhost:4200 |
| Swagger | http://localhost:4200/swagger |
| Health | http://localhost:4200/health |
| Mailpit (correo de recuperación) | http://localhost:8025 |

Todo pasa por nginx en el mismo origen: nginx sirve la SPA y hace proxy de `/api`, `/AbpUserConfiguration`, `/swagger`, `/health` y `/signalr` (WebSocket) hacia `api:8080`. Por eso no hay CORS en el navegador y `frontend/src/assets/appconfig.production.json` deja `remoteServiceBaseUrl` y `appBaseUrl` vacíos.

### Swagger expuesto en Production

`/swagger` queda accesible vía nginx aun en `Production` porque el enunciado de la prueba lo pide como entregable verificable. Es una decisión consciente; en un despliegue real conviene restringirlo (red interna, autenticación básica en nginx o desactivarlo). La API no publica puerto: solo nginx le llega, y por eso la API sólo confía en `X-Forwarded-*` desde la subred fija de compose (`App__ForwardedHeaders__KnownNetworks=172.28.0.0/16`).

## Healthcheck del API

Usa `curl http://localhost:8080${API_HEALTH_PATH:-/health}`. `/health` verifica la conexión a PostgreSQL. `API_HEALTH_PATH` sólo sirve para apuntar a otra ruta si fuera necesario.

## Smoke y Postman

Con el stack arriba (`docker compose ps`: api `healthy`, migrator `exited (0)`):

```powershell
# Windows (PowerShell 5.1 o 7)
$env:ADMIN_PASSWORD = '<contraseña de administrador01>'   # App__AdminPassword del .env
./scripts/smoke.ps1 http://localhost:4200
```

```bash
# Linux / macOS / Git Bash
ADMIN_PASSWORD='<contraseña de administrador01>' ./scripts/smoke.sh http://localhost:4200
```

El smoke comprueba: `GET /health` 200; login de `administrador01` con un token JWE de 5 partes; `GET /api/services/app/Welcome/GetSummary` 200 con ese token; `POST /api/TokenAuth/Logout` y luego el mismo token responde 401. Sale con código distinto de 0 si algo falla. La contraseña sólo se lee de `ADMIN_PASSWORD`: nunca va como argumento ni se imprime. La URL por defecto es `http://localhost:4200`.

La colección Postman se corre con newman:

```powershell
./scripts/run-postman.ps1                       # entorno docker (http://localhost:4200)
./scripts/run-postman.ps1 -Environment local    # API local (https://localhost:44311)
./scripts/run-postman.ps1 -Newman E:\tools\newman\node_modules\.bin\newman.cmd
```

`run-postman.ps1` toma `ADMIN_PASSWORD` y `DEMO_PASSWORD` del entorno o, si faltan, `App__AdminPassword` y `App__DemoUserPassword` del `.env` de la raíz, y los pasa a newman con `--env-var` (la colección necesita los usuarios demo: `App__SeedDemoData=true`). Usa `newman` del PATH o la ruta de `-Newman`; si es un envoltorio `.cmd` de npm, ejecuta `newman.js` con `node` directamente, porque `cmd.exe` altera los caracteres `^`, `%` y `!` de las contraseñas. Las contraseñas no deben contener `"` ni `\` (la colección las inserta en cuerpos JSON). La colección crea datos (usuarios, socios, importaciones): conviene correrla sobre una BD recién creada (`docker compose down -v` y `up`).
## Logs

- Consola de cada contenedor: `docker compose logs -f api` (también `migrator`, `postgres`, `web`).
- Archivos de la API (Serilog): volumen nombrado `apilogs` montado en `/app/App_Data/Logs` (`app-*.log`, `audit-*.json`).

```bash
docker compose exec api ls /app/App_Data/Logs
docker compose cp api:/app/App_Data/Logs ./logs-api
```

## Operación

```bash
docker compose down            # detiene, conserva BD y logs
docker compose down -v         # además BORRA la BD (pgdata) y los logs (apilogs): reset completo
docker compose up -d --build   # reconstruye tras cambios de código
docker compose run --rm migrator   # volver a correr migraciones/seed (idempotente)
```

Reset de la BD sin tocar los logs: `docker compose down && docker volume rm gimnasio_pgdata && docker compose up -d`.

## Notas de las imágenes

- .NET 8 (`aspnet:8.0` en API y Migrator; el Migrator también necesita el framework ASP.NET), usuario no root `app`, API en el puerto 8080 (`Kestrel__Endpoints__Http__Url=http://+:8080`), `TZ=America/Guayaquil`, entorno `Production` explícito en api y migrator.
- `appsettings.Development.json` nunca entra a la imagen (`backend/.dockerignore` + `CopyToPublishDirectory=Never`).
- Los Dockerfiles .NET usan `backend/` como contexto y copian `backend/db/` (scripts SQL embebidos por el proyecto EF).
- `frontend/Dockerfile` compila Angular en `node:20-bookworm-slim` con `npm ci` (usa `.npmrc`: `legacy-peer-deps`). `package-lock.json` ya trae los binarios nativos de Linux (rollup, esbuild, lmdb, msgpackr-extract), así que no hace falta compilar nada con node-gyp.

## Problemas frecuentes

| Síntoma | Causa / solución |
|---|---|
| `required variable ... is missing a value` | Falta esa variable en `.env` |
| `migrator` sale con código 1 | `docker compose logs migrator`: normalmente cadena de conexión distinta de `POSTGRES_*`, o `App__AdminPassword` inválida |
| `api` nunca queda healthy | Ver `docker compose logs api` (normalmente PostgreSQL inaccesible o una clave de JWT/cifrado inválida) |
| Puerto 4200 ocupado | Cambiar `WEB_PORT` y las URLs `App__*` de `.env` |
