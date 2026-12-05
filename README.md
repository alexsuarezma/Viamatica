# Viamatica — Gestión de atención en gimnasios

Sistema para gestionar la atención en los puntos de servicio de una cadena de gimnasios: usuarios internos con aprobación, asignación de asesores a puntos de atención, emisión de turnos con código diario (`INS0001`), atención al socio (inscripción, pago, cambio de plan, cambio de forma de pago, cancelación), socios, planes de membresía, carga masiva desde `.xlsx`/`.csv` y un dashboard para el administrador.

Es la solución de la prueba técnica .NET Core + Angular descrita en [`prueba-netcore-angular.md`](prueba-netcore-angular.md).

- **Backend:** API REST en .NET 8 sobre ASP.NET Boilerplate 9.4.1, EF Core 8 y PostgreSQL 16. DDD, JWT con claims cifrados (JWE), Serilog, funciones PostgreSQL.
- **Frontend:** SPA Angular 18 sin zone.js, plantilla Metronic 8 (demo27) sobre Bootstrap 5, menú cargado desde la base de datos según el rol.

## Estructura del repositorio

| Carpeta | Corresponde a | Contenido |
|---|---|---|
| [`backend/`](backend/README.md) | **Backend** del enunciado | Solución .NET (`StarterKit.Project.sln`), API, Migrator y pruebas |
| [`frontend/`](frontend/README.md) | **Frontend** del enunciado | SPA Angular |
| [`backend/db/StoreProcedure/`](backend/db/StoreProcedure/README.md) | Scripts de funciones y procedimientos | 8 scripts `.sql` versionados y su catálogo |
| [`postman/`](postman/) | Colección Postman | Colección, entornos `local`/`docker`, generador y archivos de muestra para la carga masiva |
| [`AI/`](AI/) | Carpeta "AI" del enunciado | Plan, tablero y bitácora, orquestación, prompts y registro de sesiones |
| [`.claude/`](.claude/) | Agentes y skills usados con IA | Roles (`agents/`) y skills (`skills/*/SKILL.md`) |
| [`docs/`](docs/) | Documentación | Requisitos, arquitectura, ADRs, contrato API, diseño, operación y QA |
| `docker-compose.yml`, `.env.example` | Dockerización | Stack completo con PostgreSQL, Migrator, API, web y Mailpit |

## Arranque rápido con Docker

Requisitos: Docker Engine 20.10+ con Compose v2, y los puertos `4200` y `8025` libres.

```bash
cp .env.example .env            # completar todos los valores <...>
docker compose up -d --build
docker compose ps               # migrator "exited (0)", api "healthy"
```

`.env` no se versiona. Para generar las claves:

```bash
openssl rand -base64 32         # Authentication__JwtBearer__SecurityKey
openssl rand -base64 32         # Authentication__JwtBearer__EncryptionKey (32 bytes exactos)
openssl rand -base64 32         # Encryption__Key (AES-256; si se pierde, se pierden los datos cifrados)
openssl rand -hex 16            # App__PassPhrase
```

El orden de arranque es `postgres` → `migrator` (migraciones, seed y funciones SQL; termina) → `api` → `web`. `mailpit` arranca junto a la API.

| Qué | URL |
|---|---|
| Aplicación | http://localhost:4200 |
| Swagger (por nginx) | http://localhost:4200/swagger |
| Health | http://localhost:4200/health |
| Mailpit (correos de recuperación de contraseña) | http://localhost:8025 |

nginx sirve la SPA y reenvía `/api`, `/AbpUserConfiguration`, `/swagger`, `/health` y `/signalr` a la API. PostgreSQL y la API no publican puertos en el host. Detalle de operación, logs y problemas frecuentes: [`docs/operacion/docker.md`](docs/operacion/docker.md).

## Arranque local sin Docker

Requisitos: .NET SDK 8, Node.js con npm (Angular 18) y un PostgreSQL accesible.

1. Configuración del backend (ver [`docs/operacion/configuracion.md`](docs/operacion/configuracion.md)):
   copiar `appsettings.Development.example.json` a `appsettings.Development.json` en `backend/src/StarterKit.Project.Web.Host/` y en `backend/src/StarterKit.Project.Migrator/`, y completar cadena de conexión y claves. Los dos deben usar la misma cadena de conexión, `App:PassPhrase` y `Encryption:Key`. Estos archivos están ignorados por git.
2. Base de datos, seed y funciones SQL:
   ```bash
   cd backend/src/StarterKit.Project.Migrator && dotnet run -- -q
   ```
3. API (https://localhost:44311, Swagger en `/swagger`):
   ```bash
   cd backend/src/StarterKit.Project.Web.Host && dotnet run
   ```
   Sin perfil de lanzamiento, definir `ASPNETCORE_ENVIRONMENT=Development`.
4. Frontend (http://localhost:4200):
   ```bash
   cd frontend && npm ci && npm start
   ```

## Usuarios

No hay contraseñas en el repositorio. Las define quien despliega:

| Usuario | Rol | Contraseña | Cuándo existe |
|---|---|---|---|
| `administrador01` | Admin | Valor de `App__AdminPassword` | Siempre. La contraseña sólo se usa al crearlo; si ya existe no se cambia |
| `supervisor01` | Supervisor | Valor de `App__DemoUserPassword` | Con `App__SeedDemoData=true` y `App__DemoUserPassword` definido |
| `asesor0001`, `asesor0002` | Asesor | Valor de `App__DemoUserPassword` | Igual que el anterior |

Ambas contraseñas deben tener de 10 a 30 caracteres, con mayúscula, minúscula, dígito y carácter especial. Con datos demo el seed crea además 3 puntos de atención (asesor0001 en el 1 y asesor0002 en el 2), 3 planes con beneficios y 5 socios. Si `App__SeedDemoData=true` pero falta `App__DemoUserPassword`, se crean los datos sin los usuarios demo.

Los socios no inician sesión.

## Roles

Los permisos de cada rol salen de `RolePermissionMatrix` (Core) y se sincronizan en cada seed. El menú lateral se lee de la base de datos (`fn_menu_by_user`) según el rol.

| Rol | Qué hace |
|---|---|
| **Admin** | Crea y edita usuarios Supervisor y Asesor, aprueba o rechaza los creados por supervisores, cambia estados y desbloquea, carga masiva de usuarios. Mantiene puntos de atención, planes con beneficios y los 5 catálogos (estados de usuario, tipos y estados de atención, estados de membresía, formas de pago). Ve el dashboard y la bienvenida con el total general de turnos atendidos. No atiende socios ni gestiona socios |
| **Supervisor** | Crea usuarios Supervisor y Asesor, que quedan pendientes de aprobación del Admin; carga masiva de usuarios (también pendientes). Asigna asesores a los puntos (máx. 2 por punto), fuerza el cierre de sesiones de punto, emite, reasigna y anula turnos. En la bienvenida ve los turnos atendidos que él emitió y sus usuarios pendientes |
| **Asesor** | Abre la sesión de su punto (sólo un asesor a la vez por punto) y atiende turnos: inscripción, pago, cambio de plan, cambio de forma de pago y cancelación. Mantiene socios (búsqueda por identificación, edición, estado, carga masiva) |

Matriz completa de permisos: [`docs/api/contrato-api.md`](docs/api/contrato-api.md) §8.

## Entregables del enunciado

| Entregable | Dónde |
|---|---|
| Backend y Frontend dockerizados y comunicados | `docker-compose.yml`, `backend/src/StarterKit.Project.Web.Host/Dockerfile`, `backend/src/StarterKit.Project.Migrator/Dockerfile`, `frontend/Dockerfile`, [`docs/operacion/docker.md`](docs/operacion/docker.md) |
| README de cada proyecto | Este archivo, [`backend/README.md`](backend/README.md), [`frontend/README.md`](frontend/README.md) |
| Scripts de stored procedures / funciones | [`backend/db/StoreProcedure/`](backend/db/StoreProcedure/README.md) (7 funciones y 1 procedimiento) |
| Postman con el CRUD de cada tabla, registro de usuarios y login | [`postman/GimnasioAtencion.postman_collection.json`](postman/GimnasioAtencion.postman_collection.json) y entornos `local`/`docker` |
| Carpeta AI con skills y prompts | [`AI/`](AI/) (plan, tablero, prompts) y [`.claude/`](.claude/) (agentes y skills) |
| Serilog para CUD, errores, alertas e inicios de sesión | `App_Data/Logs/app-*.log` y `audit-*.json` (ver [`backend/README.md`](backend/README.md#serilog-y-auditoría)) |
| Swagger | `/swagger` |

## Pruebas

```bash
cd backend && dotnet build StarterKit.Project.sln && dotnet test
cd frontend && npm run lint && npm run test:ci && npm run build
```

`dotnet test` sobre la solución incluye `StarterKit.Project.IntegrationTests`, que levanta `postgres:16-alpine` con Testcontainers: necesita Docker en ejecución. Para correr sólo las unitarias: `dotnet test test/StarterKit.Project.Tests`.

Colección Postman con newman. La colección crea sus propios usuarios en cada corrida; `adminPassword` es la contraseña de `administrador01` y `demoPassword` la que se asigna a los usuarios que crea (misma regla de contraseña). No se versionan: se pasan por línea de comandos.

```bash
# contra Docker (http://localhost:4200)
npx newman run postman/GimnasioAtencion.postman_collection.json -e postman/docker.postman_environment.json \
  --env-var "adminPassword=<contraseña de administrador01>" --env-var "demoPassword=<contraseña válida>"

# contra la API local (https://localhost:44311)
npx newman run postman/GimnasioAtencion.postman_collection.json -e postman/local.postman_environment.json --insecure \
  --env-var "adminPassword=<contraseña de administrador01>" --env-var "demoPassword=<contraseña válida>"
```

Resultados de la última verificación: [`docs/qa/reporte-final.md`](docs/qa/reporte-final.md).

## Documentación

| Tema | Archivo |
|---|---|
| Requisitos y criterios de aceptación | [`docs/requisitos/criterios-aceptacion.md`](docs/requisitos/criterios-aceptacion.md) |
| Supuestos y decisiones | [`docs/requisitos/supuestos.md`](docs/requisitos/supuestos.md) |
| Trazabilidad REQ → tareas → pruebas | [`docs/requisitos/trazabilidad.md`](docs/requisitos/trazabilidad.md) |
| Arquitectura | [`docs/arquitectura/arquitectura.md`](docs/arquitectura/arquitectura.md) |
| Modelo de dominio | [`docs/arquitectura/modelo-dominio.md`](docs/arquitectura/modelo-dominio.md) |
| ADRs | [`docs/arquitectura/adr/`](docs/arquitectura/adr/README.md) |
| Contrato API v1 | [`docs/api/contrato-api.md`](docs/api/contrato-api.md) |
| Design system y pantallas | [`docs/design/design-system.md`](docs/design/design-system.md), [`docs/design/pantallas/`](docs/design/pantallas/) |
| Configuración y secretos | [`docs/operacion/configuracion.md`](docs/operacion/configuracion.md) |
| Docker | [`docs/operacion/docker.md`](docs/operacion/docker.md) |
| Reporte final de QA | [`docs/qa/reporte-final.md`](docs/qa/reporte-final.md) |
| Plan y tablero del desarrollo con IA | [`AI/PLAN-DESARROLLO.md`](AI/PLAN-DESARROLLO.md), [`AI/TABLERO.md`](AI/TABLERO.md) |
