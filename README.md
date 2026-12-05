# Viamatica — Gestión de atención en gimnasios

Sistema para gestionar la atención en los puntos de servicio de una cadena de gimnasios. Es la solución de la prueba técnica .NET Core + Angular descrita en [`prueba-netcore-angular.md`](prueba-netcore-angular.md).

- **Backend** (`backend/`): API REST en .NET 8 sobre ASP.NET Boilerplate 9.4.1, EF Core 8 y PostgreSQL 16. DDD, JWT con claims cifrados (JWE), Serilog y funciones PostgreSQL.
- **Frontend** (`frontend/`): SPA Angular 18 sin zone.js, plantilla Metronic 8 (demo27) sobre Bootstrap 5. El menú se carga desde la base de datos según el rol.

## Contenido

1. [Funcionalidades](#funcionalidades)
2. [Estructura del repositorio](#estructura-del-repositorio)
3. [Levantar con Docker (recomendado)](#levantar-con-docker-recomendado)
4. [El archivo `.env`, variable por variable](#el-archivo-env-variable-por-variable)
5. [Qué crea el seed](#qué-crea-el-seed)
6. [Usuarios y roles](#usuarios-y-roles)
7. [Operación del stack](#operación-del-stack)
8. [Problemas frecuentes](#problemas-frecuentes)
9. [Levantar sin Docker (desarrollo)](#levantar-sin-docker-desarrollo)
10. [Pruebas](#pruebas)
11. [Entregables del enunciado](#entregables-del-enunciado)
12. [Documentación](#documentación)

---

## Funcionalidades

- **Inicio de sesión con JWT cifrado (JWE).** Hay logout real: el token queda revocado. Tras 5 intentos fallidos la cuenta se bloquea 15 minutos.
- **Recuperación de contraseña por enlace.** El enlace llega por correo y su código es de un solo uso, con vigencia de 30 minutos. La aplicación nunca muestra ni devuelve una contraseña.
- **Usuarios internos con aprobación.** El Administrador crea usuarios activos. Lo que crea el Supervisor queda *pendiente* hasta que el Administrador lo aprueba o rechaza.
- **Datos sensibles cifrados en la base.** El correo y la identificación van cifrados con AES-256 (`enc:v1:…`). Las contraseñas se guardan como hash PBKDF2.
- **Puntos de atención.** Admiten como máximo 2 asesores asignados, y solo un asesor puede tener la sesión abierta en un punto a la vez.
- **Turnos con código diario por tipo de atención.** El código tiene 7 caracteres (`INS0001`, `PAG0002`…) y se reinicia cada día. Lo genera la función `fn_ticket_next_code`.
- **Atención al socio por el asesor.** El asesor abre la sesión de su punto, toma un turno de la cola, identifica o registra al socio y ejecuta uno o varios procesos: inscripción, pago, cambio de plan, cambio de forma de pago o cancelación.
- **Reglas validadas contra el estado actual.** No se cancela una membresía ya cancelada, no se paga una que no está vigente, no se atiende un turno que no está pendiente y no se opera un punto sin sesión.
- **Socios, planes con beneficios y 5 catálogos administrables.**
- **Carga masiva** de usuarios y socios desde `.xlsx` o `.csv`, con un reporte de errores por fila.
- **Bienvenida según el rol y dashboard del Administrador.** El dashboard muestra indicadores de usuarios, puntos y personal, con filtro de fechas.
- **Menú desde la base de datos según el rol.** Se define solo por seed: no hay pantallas para editarlo.
- **Serilog.** Registra altas, cambios y bajas (auditoría), errores, alertas de seguridad e inicios de sesión.

## Estructura del repositorio

| Carpeta | Corresponde a | Contenido |
|---|---|---|
| [`backend/`](backend/README.md) | **Backend** del enunciado | Solución .NET (`StarterKit.Project.sln`): API, Migrator y pruebas |
| [`frontend/`](frontend/README.md) | **Frontend** del enunciado | SPA Angular |
| [`backend/db/StoreProcedure/`](backend/db/StoreProcedure/README.md) | Scripts de funciones y procedimientos | Scripts `.sql` versionados y su catálogo |
| [`postman/`](postman/) | Colección Postman | Colección, entornos `local` y `docker`, y archivos de muestra para la carga masiva |
| [`scripts/`](scripts/) | Smoke test | `smoke.ps1` / `smoke.sh` (levanta el stack y corre Postman) y `run-postman.ps1` |
| [`AI/`](AI/) | Carpeta "AI" del enunciado | Plan, tablero y bitácora, orquestación y prompts |
| [`.claude/`](.claude/) | Agentes y skills usados con IA | Roles (`agents/`) y skills (`skills/*/SKILL.md`) |
| [`docs/`](docs/) | Documentación | Requisitos, arquitectura, ADRs, contrato API, diseño, operación y QA |
| `docker-compose.yml`, `.env.example` | Dockerización | Stack completo: PostgreSQL, Migrator, API, web (nginx) y Mailpit |

---

## Levantar con Docker (recomendado)

### Requisitos

- Docker Engine 20.10+ con Compose v2 (`docker compose version`). En Windows, Docker Desktop con WSL 2.
- Los puertos **4200** (aplicación) y **8025** (Mailpit) libres en el host.
- Unos 5 GB libres para las imágenes. La primera compilación tarda varios minutos.

### Paso 1 — Crear el `.env`

```bash
cp .env.example .env          # PowerShell: Copy-Item .env.example .env
```

Abre `.env` y reemplaza **todos** los valores `<...>`. La sección siguiente explica cada variable. Un `.env` mínimo para evaluar se ve así; los valores entre `«»` son los que tienes que generar o elegir:

```dotenv
POSTGRES_USER=viamatica
POSTGRES_PASSWORD=«contraseña de la BD, sin ; ni =»
POSTGRES_DB=viamatica
ConnectionStrings__Default=Host=postgres;Port=5432;Database=viamatica;Username=viamatica;Password=«la misma de POSTGRES_PASSWORD»

Authentication__JwtBearer__SecurityKey=«openssl rand -base64 32»
Authentication__JwtBearer__EncryptionKey=«openssl rand -base64 32»
Encryption__Key=«openssl rand -base64 32»
App__PassPhrase=«openssl rand -hex 16»

App__AdminPassword=«p. ej. Admin.Gym2026!»
App__SeedDemoData=true
App__DemoUserPassword=«p. ej. Demo.Gym2026!»
```

El resto de variables (direcciones, puertos y SMTP) ya trae valores que funcionan con el compose.

**Generar las claves:**

```bash
# Linux, macOS o Git Bash
openssl rand -base64 32   # repetir una vez por cada clave base64
openssl rand -hex 16      # App__PassPhrase
```

```powershell
# PowerShell 7
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

> `.env` está en `.gitignore`: nunca se commitea. Guarda una copia segura de `Encryption__Key`. Si se pierde, los correos e identificaciones ya cifrados quedan ilegibles.

### Paso 2 — Construir y levantar

```bash
docker compose up -d --build
```

El arranque sigue este orden:

```
postgres (healthy) ──► migrator (migra, siembra, despliega funciones SQL y TERMINA con código 0)
                                   │
                                   ▼
                     api (healthy) ──► web (nginx)          mailpit arranca junto a la API
```

### Paso 3 — Verificar

```bash
docker compose ps
```

Lo esperado:

| Servicio | Estado esperado |
|---|---|
| `postgres` | `running (healthy)` |
| `migrator` | `exited (0)`. Es correcto: es un proceso que corre una vez y termina |
| `api` | `running (healthy)` |
| `web` | `running`; queda `healthy` unos segundos después |
| `mailpit` | `running (healthy)` |

```bash
curl http://localhost:4200/health        # {"status":"Healthy"}
```

### Paso 4 — Entrar

| Qué | URL |
|---|---|
| Aplicación | http://localhost:4200 |
| Swagger | http://localhost:4200/swagger |
| Health | http://localhost:4200/health |
| Mailpit (bandeja de los correos de recuperación) | http://localhost:8025 |

Inicia sesión con `administrador01` y el valor que pusiste en `App__AdminPassword`. Si activaste los datos demo, también puedes entrar con `supervisor01`, `asesor0001` o `asesor0002` usando `App__DemoUserPassword`. Ver [Usuarios y roles](#usuarios-y-roles).

nginx sirve la SPA y reenvía `/api`, `/AbpUserConfiguration`, `/swagger`, `/health` y `/signalr` a la API, todo en el mismo origen. PostgreSQL y la API **no** publican puertos en el host. Para consultar la base: `docker compose exec postgres psql -U <POSTGRES_USER> -d <POSTGRES_DB>`.

**Probar la recuperación de contraseña:** en el login entra a "¿Olvidaste tu contraseña?" y escribe el correo de un usuario demo (p. ej. `asesor0001@gimnasio.local`). Abre el correo en Mailpit y sigue el enlace. El enlace funciona una sola vez.

---

## El archivo `.env`, variable por variable

Todas las variables con `__` son configuración de ASP.NET Core (`Seccion__Clave` equivale a `Seccion:Clave`). Si falta una obligatoria, `docker compose` se detiene y dice cuál es.

### Base de datos

| Variable | Obligatoria | Qué poner |
|---|---|---|
| `POSTGRES_USER` | Sí | Usuario que crea el contenedor de PostgreSQL |
| `POSTGRES_PASSWORD` | Sí | Su contraseña. **No uses `;` ni `=`**, porque rompen la cadena de conexión |
| `POSTGRES_DB` | Sí | Nombre de la base |
| `ConnectionStrings__Default` | Sí | Cadena para la API y el Migrator. El host es **`postgres`** (el nombre del servicio, no `localhost`), y usuario, contraseña y base deben coincidir con las tres de arriba |

### Seguridad y claves

| Variable | Obligatoria | Qué poner |
|---|---|---|
| `Authentication__JwtBearer__SecurityKey` | Sí | Clave de **firma** del JWT (HS256), mínimo 32 bytes: `openssl rand -base64 32` |
| `Authentication__JwtBearer__EncryptionKey` | Sí | Clave de **cifrado** de los claims (JWE A256KW), exactamente 32 bytes en base64: `openssl rand -base64 32` |
| `Encryption__Key` | Sí | Clave AES-256 (32 bytes en base64) con la que se cifran correo e identificación. **No la cambies después del primer arranque**: el Migrator detecta el cambio y se detiene para no corromper los datos |
| `App__PassPhrase` | Sí | Frase con la que ABP cifra settings sensibles (p. ej. la contraseña SMTP). Cualquier valor aleatorio: `openssl rand -hex 16` |

Cambiar las claves de JWT solo invalida las sesiones abiertas. Cambiar `Encryption__Key` sobre una base existente **no está soportado**.

### Usuarios iniciales y datos demo

| Variable | Obligatoria | Qué poner |
|---|---|---|
| `App__AdminPassword` | Sí | Contraseña de `administrador01`. Debe tener de 10 a 30 caracteres, con mayúscula, minúscula, dígito y carácter especial. **Solo se usa al crear el usuario**: si ya existe, cambiar esta variable no cambia su contraseña |
| `App__SeedDemoData` | No (`false`) | `true` crea los datos demo descritos en [Qué crea el seed](#qué-crea-el-seed). Recomendado para evaluar |
| `App__DemoUserPassword` | Si `App__SeedDemoData=true` | Contraseña común de `supervisor01`, `asesor0001` y `asesor0002`, con la misma regla. Si falta, se crean puntos, planes y socios, pero no los usuarios demo |
| `App__CommandTimeout` | No (`60`) | Timeout en segundos de las funciones SQL |

### Direcciones y puertos

| Variable | Por defecto | Para qué |
|---|---|---|
| `WEB_PORT` | `4200` | Puerto del host donde se publica nginx |
| `MAILPIT_UI_PORT` | `8025` | Puerto del host de la bandeja de Mailpit |
| `App__ServerRootAddress`, `App__ClientRootAddress` | `http://localhost:4200/` | Raíz pública de la app. Se usa para armar el enlace del correo de recuperación |
| `App__CorsOrigins` | `http://localhost:4200` | Orígenes permitidos, separados por coma |
| `API_HEALTH_PATH` | `/health` | Ruta del healthcheck de la API (opcional) |

> Si cambias `WEB_PORT`, cambia también las tres `App__*` de esta tabla al nuevo puerto.

### Correo (SMTP)

| Variable | Por defecto | Para qué |
|---|---|---|
| `Smtp__Host` / `Smtp__Port` | `mailpit` / `1025` | Servidor SMTP. Con los valores por defecto los correos quedan en Mailpit, no salen a internet |
| `Smtp__UserName` / `Smtp__Password` | vacíos | Credenciales de un SMTP real. Vacíos = envío anónimo, como necesita Mailpit |
| `Smtp__EnableSsl` | `false` | `true` para un SMTP real con TLS |
| `Smtp__DefaultFromAddress` | `no-reply@gimnasio.local` | Remitente |

---

## Qué crea el seed

El seed corre en el **Migrator** en cada `docker compose up`, y también al arrancar la API. Es **idempotente**: solo agrega lo que falta y nunca duplica ni pisa lo que ya editaste. Hace estos pasos en orden:

| # | Qué | Detalle |
|---|---|---|
| 1 | Migraciones EF | Crea o actualiza todas las tablas, índices únicos y parciales, y checks |
| 2 | Tenant único | Tenant `Default` (Id 1). El sistema es single-tenant |
| 3 | Roles | `Admin` (Administrador), `Supervisor` y `Asesor`, como roles estáticos |
| 4 | Permisos por rol | Se **sincronizan en cada arranque** desde `RolePermissionMatrix`: lo que diga la matriz es lo que tiene cada rol |
| 5 | Administrador | `administrador01`, rol Admin, con la contraseña de `App__AdminPassword` |
| 6 | Catálogos | Ver la tabla siguiente. Los registros de sistema no se pueden eliminar |
| 7 | Menú por rol | Tablas `Menus` y `RoleMenus`. Es la única fuente del menú lateral (ver [Usuarios y roles](#usuarios-y-roles)) |
| 8 | Funciones SQL | Despliega los scripts de `backend/db/StoreProcedure/` con `CREATE OR REPLACE` |
| 9 | Configuración | Bloqueo de cuenta tras 5 intentos fallidos, por 900 segundos |
| 10 | Cifrado | Cifra datos sensibles que hubieran quedado en texto plano y verifica que `Encryption__Key` sea la misma de siempre |
| 11 | Datos demo | Solo con `App__SeedDemoData=true` (ver más abajo) |

**Catálogos sembrados:**

| Catálogo | Valores |
|---|---|
| Estados de usuario | `ACT` Activo · `PEN` Pendiente de aprobación · `REC` Rechazado · `INA` Inactivo · `BLO` Bloqueado |
| Tipos de atención | `INS` Inscripción · `PAG` Pago de membresía · `CPL` Cambio de plan · `CFP` Cambio de forma de pago · `CAN` Cancelación de membresía |
| Estados de atención | Pendiente · En atención · Finalizada · Anulada |
| Estados de membresía | `ACT` Activa · `CPL` Cambio de plan · `REE` Reemplazada · `CAN` Cancelada · `VEN` Vencida |
| Formas de pago | Efectivo · Tarjeta de crédito · Tarjeta de débito · Transferencia · Débito automático |

**Datos demo** (`App__SeedDemoData=true`):

| Qué | Detalle |
|---|---|
| Usuarios | `supervisor01` (Sofía Vera), `asesor0001` (Andrés Molina) y `asesor0002` (Carla Paredes). Correo `<usuario>@gimnasio.local` y contraseña `App__DemoUserPassword` |
| Puntos de atención | "Punto de atención 1" con `asesor0001` asignado, "Punto de atención 2" con `asesor0002` y "Punto de atención 3" sin asesor |
| Planes | Mensual (1 mes, $35), Trimestral (3 meses, $95) y Anual (12 meses, $330), cada uno con sus beneficios |
| Socios | 5 socios con identificaciones `0923456701` a `0923456705`, sin membresía, listos para inscribir |

---

## Usuarios y roles

No hay contraseñas en el repositorio: las define quien despliega en el `.env`. Se inicia sesión con el **nombre de usuario** o el correo.

| Usuario | Rol | Contraseña | Cuándo existe |
|---|---|---|---|
| `administrador01` | Admin | `App__AdminPassword` | Siempre |
| `supervisor01` | Supervisor | `App__DemoUserPassword` | Con datos demo |
| `asesor0001`, `asesor0002` | Asesor | `App__DemoUserPassword` | Con datos demo |

Los socios no inician sesión. Las reglas para los usuarios que se crean desde la app son estas:
- **Nombre de usuario:** de 10 a 24 caracteres, empieza con letra y tiene al menos 2 dígitos.
- **Contraseña:** de 10 a 30 caracteres, con mayúscula, minúscula, dígito y carácter especial.

| Rol | Qué hace | Menú que ve |
|---|---|---|
| **Admin** | Crea y edita usuarios Supervisor y Asesor; aprueba o rechaza los creados por supervisores; cambia estados y desbloquea; carga masiva de usuarios. Mantiene puntos de atención, planes con beneficios y los catálogos. Ve el dashboard. **No** atiende ni gestiona socios. El rol Admin no se puede asignar desde la app | Bienvenida, Dashboard, Seguridad (Usuarios, Roles), Atención (Puntos de atención), Planes, Catálogos |
| **Supervisor** | Crea usuarios Supervisor y Asesor, que quedan **pendientes** de aprobación del Admin; también por carga masiva. Solo ve y opera los usuarios que él creó. Asigna asesores a los puntos (máx. 2), fuerza el cierre de sesiones de punto y emite, reasigna y anula turnos | Bienvenida, Seguridad (Usuarios), Atención (Asignación de asesores, Turnos) |
| **Asesor** | Abre la sesión de su punto y atiende turnos: inscripción, pago, cambio de plan, cambio de forma de pago y cancelación. Mantiene socios: búsqueda por identificación, edición, activar/inactivar, historial y carga masiva | Bienvenida, Atención (Atención al socio), Socios |

**Recorrido sugerido con los datos demo:**
1. `supervisor01` emite un turno de tipo `INS` en el "Punto de atención 1".
2. `asesor0001` entra a *Atención al socio*, abre la sesión del punto 1 y toma el turno.
3. Busca la identificación `0923456701` e inscribe al socio en un plan.
4. Agrega otros procesos o finaliza la atención.

Los permisos de cada rol salen de `RolePermissionMatrix` (Core). Matriz completa: [`docs/api/contrato-api.md`](docs/api/contrato-api.md) §8.

---

## Operación del stack

```bash
docker compose logs -f api            # logs de la API (también: migrator, postgres, web, mailpit)
docker compose down                   # detiene; conserva la base y los logs
docker compose down -v                # detiene y BORRA la base (pgdata) y los logs: reset completo
docker compose up -d --build          # reconstruye después de cambiar código
docker compose up -d --build api      # reconstruye solo un servicio
docker compose run --rm migrator      # vuelve a correr migraciones y seed (idempotente)
```

- **Logs de Serilog** (volumen `apilogs`): `app-*.log` (aplicación, errores, inicios de sesión) y `audit-*.json` (altas, cambios y bajas, sin datos sensibles).
  ```bash
  docker compose exec api ls /app/App_Data/Logs
  docker compose cp api:/app/App_Data/Logs ./logs-api
  ```
- **Cambiar la contraseña de `administrador01`:** desde la app ("Cambiar contraseña" en el menú del usuario), o con un reset completo (`down -v`) y un nuevo valor en `App__AdminPassword`.
- **Smoke test completo:** `./scripts/smoke.ps1` (Windows) o `./scripts/smoke.sh` (Linux, macOS o Git Bash). Levanta el stack, espera `/health` y corre la colección Postman con newman.

Más detalle sobre imágenes, healthcheck y Swagger en producción: [`docs/operacion/docker.md`](docs/operacion/docker.md).

## Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| `required variable ... is missing a value` o `invalid interpolation format` | No existe `.env` o le falta esa variable. Revisa el [paso 1](#paso-1--crear-el-env). Si el `.env` está completo, revisa que ningún valor tenga `$` (escríbelo como `$$`) |
| `migrator` termina con `exited (1)` | Mira `docker compose logs migrator`. Las causas habituales son: `ConnectionStrings__Default` no coincide con `POSTGRES_*`, `App__AdminPassword` no cumple la regla, o `Encryption__Key` cambió sobre una base existente (usa la clave original o haz `down -v`) |
| `api` nunca queda `healthy` | Mira `docker compose logs api`. Suele ser una clave JWT o de cifrado inválida (no es base64 de 32 bytes) |
| No puedo entrar con `administrador01` | La contraseña es la de `App__AdminPassword` **del primer arranque**. Si la cambiaste después, no aplica (ver [Operación](#operación-del-stack)). Tras 5 intentos fallidos la cuenta queda bloqueada 15 minutos |
| No existen `supervisor01` ni los asesores | Falta `App__SeedDemoData=true` o `App__DemoUserPassword`. Agrégalos y ejecuta `docker compose run --rm migrator` |
| El correo de recuperación no aparece en Mailpit | Se envía en segundo plano: espera unos segundos. Solo se envía si el correo corresponde a un usuario **activo**, y como máximo una vez cada 5 minutos por usuario (la respuesta es la misma en todos los casos, para no revelar qué correos existen) |
| Puerto 4200 u 8025 ocupado | Cambia `WEB_PORT` o `MAILPIT_UI_PORT`, y las URLs `App__*` |
| La compilación falla por espacio | Libera espacio de Docker: `docker system prune` |

---

## Levantar sin Docker (desarrollo)

Requisitos: .NET SDK 8, Node.js 18+ con npm y un PostgreSQL accesible.

1. **Configuración del backend** (detalle en [`docs/operacion/configuracion.md`](docs/operacion/configuracion.md)): copia `appsettings.Development.example.json` a `appsettings.Development.json` en `backend/src/StarterKit.Project.Web.Host/` y en `backend/src/StarterKit.Project.Migrator/`, y completa cadena de conexión y claves. Los dos deben usar la misma cadena de conexión, `App:PassPhrase` y `Encryption:Key`. Estos archivos están ignorados por git.
2. **Base de datos, seed y funciones SQL:**
   ```bash
   cd backend/src/StarterKit.Project.Migrator && dotnet run -- -q
   ```
3. **API** (https://localhost:44311, Swagger en `/swagger`):
   ```bash
   cd backend/src/StarterKit.Project.Web.Host && dotnet run
   ```
   Sin perfil de lanzamiento, define `ASPNETCORE_ENVIRONMENT=Development`.
4. **Frontend** (http://localhost:4200):
   ```bash
   cd frontend && npm ci && npm start
   ```

> Si cambia la firma de un AppService, regenera los proxies con `frontend/nswag/refresh.bat`, con la API levantada.

## Pruebas

```bash
cd backend && dotnet build StarterKit.Project.sln && dotnet test
cd frontend && npm run lint && npm run test:ci && npm run build
```

`dotnet test` sobre la solución incluye `StarterKit.Project.IntegrationTests`, que levanta `postgres:16-alpine` con Testcontainers y por eso necesita Docker en ejecución. Para correr solo las unitarias: `dotnet test test/StarterKit.Project.Tests`.

**Colección Postman con newman.** La colección crea sus propios usuarios en cada corrida. Con el stack de Docker arriba, el script lee las contraseñas del `.env` sin mostrarlas:

```powershell
./scripts/run-postman.ps1                    # contra Docker (http://localhost:4200)
./scripts/run-postman.ps1 -Environment local # contra la API local (https://localhost:44311)
```

O directamente con newman:

```bash
npx newman run postman/GimnasioAtencion.postman_collection.json -e postman/docker.postman_environment.json \
  --env-var "adminPassword=<contraseña de administrador01>" --env-var "demoPassword=<contraseña válida>"
```

Resultados de la última verificación: [`docs/qa/reporte-final.md`](docs/qa/reporte-final.md).

## Entregables del enunciado

| Entregable | Dónde |
|---|---|
| Backend y Frontend dockerizados y comunicados | `docker-compose.yml`, Dockerfiles de `backend/src/StarterKit.Project.Web.Host/`, `backend/src/StarterKit.Project.Migrator/` y `frontend/`, [`docs/operacion/docker.md`](docs/operacion/docker.md) |
| README de cada proyecto | Este archivo, [`backend/README.md`](backend/README.md) y [`frontend/README.md`](frontend/README.md) |
| Scripts de stored procedures / funciones | [`backend/db/StoreProcedure/`](backend/db/StoreProcedure/README.md) |
| Postman con el CRUD de cada tabla, registro de usuarios y login | [`postman/GimnasioAtencion.postman_collection.json`](postman/GimnasioAtencion.postman_collection.json) y entornos `local`/`docker` |
| Carpeta AI con skills y prompts | [`AI/`](AI/) (plan, tablero, prompts) y [`.claude/`](.claude/) (agentes y skills) |
| Serilog para CUD, errores, alertas e inicios de sesión | `App_Data/Logs/app-*.log` y `audit-*.json` (ver [`backend/README.md`](backend/README.md#serilog-y-auditoría)) |
| Swagger | `/swagger` |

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

## Tecnologías

**Backend:** .NET 8, ASP.NET Boilerplate 9.4.1, EF Core 8, PostgreSQL 16 (Npgsql 8), JWT/JWE (Microsoft.IdentityModel), Serilog, MiniExcel, Swagger (Swashbuckle), xUnit y Testcontainers.

**Frontend:** Angular 18 (zoneless, standalone, signals), Metronic 8 demo27, Bootstrap 5, ngx-bootstrap, ng-apexcharts y NSwag (proxies).

**Infraestructura:** Docker Compose, nginx y Mailpit.
