# Backend — API de gestión de atención

API REST en .NET 8 sobre ASP.NET Boilerplate (ABP) 9.4.1, Entity Framework Core 8 y PostgreSQL 16 (Npgsql 8). Es la carpeta **Backend** del enunciado.

Single-tenant: todo corre en el tenant Default (Id 1). Idioma único `es-EC`. Hora de negocio America/Guayaquil.

## Requisitos

- .NET SDK 8.
- PostgreSQL 16 (local o el contenedor de `docker-compose.yml`).
- Docker en ejecución, sólo para las pruebas de integración (Testcontainers).
- `dotnet-ef` 8.x, sólo para crear migraciones nuevas.

## Arquitectura

DDD sobre las capas de ABP ([ADR-001](../docs/arquitectura/adr/ADR-001-ddd-sobre-abp.md), [arquitectura](../docs/arquitectura/arquitectura.md)).

| Proyecto | Capa | Contiene |
|---|---|---|
| `StarterKit.Project.Core` | Dominio | Entidades (`FullAuditedEntity`, setters privados, factory y métodos de comportamiento), value objects (`Identification`, `MobilePhone`, `EmergencyContact`, `TicketCode`), managers (`*Manager`), puertos (`IStoredProcedureExecutor`, `IFieldEncryptor`, `IBusinessClock`, consultas SQL), permisos y `RolePermissionMatrix`, localización (`Localization/SourceFiles/Project*.xml`) |
| `StarterKit.Project.Application` | Aplicación | AppServices (endpoints), DTOs, perfiles de AutoMapper, importación, workers |
| `StarterKit.Project.EntityFrameworkCore` | Infraestructura | `ProjectDbContext`, `IEntityTypeConfiguration` por módulo, converters (VO y cifrado), interceptor de auditoría, adaptadores SQL (`Sql*`), migraciones, seed, scripts SQL embebidos |
| `StarterKit.Project.Web.Core` | Web | `TokenAuthController` (login/logout), `ImportController`, JWE, middleware de correlation id, filtro de excepciones |
| `StarterKit.Project.Web.Host` | Host | `Startup`, Swagger, CORS, `/health`, configuración |
| `StarterKit.Project.Migrator` | Consola | Aplica migraciones, seed y funciones SQL |

Reglas:

- Los AppServices orquestan; las reglas viven en las entidades y los managers.
- Los errores de negocio son `BusinessRuleException` / `UserFriendlyException` con texto localizado y responden HTTP 400.
- Borrado lógico en todas las entidades del dominio (`IsDeleted`).
- Los endpoints son AppServices publicados por ABP en `/api/services/app/{Servicio}/{Metodo}`. Sólo hay controllers para login/logout y para la carga masiva y sus plantillas.

## Módulos

Todo lo nuevo sigue el eje `App/{Modulo}/{Recurso}` en Core y Application, y `Configurations/{Modulo}` en EF.

| Módulo | Recursos |
|---|---|
| `Security` | `Users` (administración, aprobación, estados), `UserStatuses`, `UserSessions`, `Menus`, `Welcome` |
| `Attention` | `FrontDesks` (puntos y asignación de asesores), `DeskSessions` (sesión exclusiva del asesor en el punto), `Tickets` (turnos y atenciones), `AttentionTypes`, `AttentionStatuses` |
| `Members` | `Members` (socios) |
| `Memberships` | `Plans` (con beneficios), `Memberships` (inscripción, cambio de plan, cambio de forma de pago, cancelación), `Payments`, `MembershipStatuses`, `PaymentMethods` |
| `Dashboard` | Indicadores de usuarios, puntos y personal (sólo Admin) |
| `Shared` | Excepción de negocio, catálogo base, reloj de negocio, value objects, cifrado, logging, ejecutor SQL, importación |

Los catálogos heredan `CatalogAppServiceBase`. El contrato de cada endpoint está en [`docs/api/contrato-api.md`](../docs/api/contrato-api.md) y el modelo en [`docs/arquitectura/modelo-dominio.md`](../docs/arquitectura/modelo-dominio.md).

## Autenticación y sesiones

[ADR-003](../docs/arquitectura/adr/ADR-003-jwt-claims-cifrados-jwe.md).

- `POST /api/TokenAuth/Authenticate` devuelve un JWT con los claims cifrados (JWE): firma HS256 y cifrado A256KW + A256CBC-HS512. El token tiene 5 partes; un JWS plano se rechaza con 401. Vigencia: 60 minutos (`Authentication:JwtBearer:ExpirationMinutes`).
- Cada login crea un `UserSession` (Id `Guid`, `Jti`). `POST /api/TokenAuth/Logout` la cierra y el mismo token pasa a 401. La revocación se consulta con una caché de 1 minuto.
- El Admin lista y revoca sesiones con `UserSession/GetAll` y `UserSession/Revoke`.
- Sólo inician sesión usuarios en estado `ACT`. Bloqueo tras 5 intentos fallidos durante 900 s.
- Al pasar un usuario a `INA`, `BLO` o `REC`, eliminarlo o restablecer su contraseña se revocan sus sesiones. El logout cierra también su sesión de punto.
- Recuperación de contraseña por correo con código de 30 minutos (SMTP por `Smtp:*`; en Docker, Mailpit).

## Datos sensibles

[ADR-002](../docs/arquitectura/adr/ADR-002-proteccion-datos-sensibles.md).

| Dato | Protección |
|---|---|
| Contraseña | Hash PBKDF2 de ABP |
| Correo e identificación del usuario; identificación y correo del socio | AES-256 determinístico autenticado (SIV), prefijo `enc:v1:`, columnas de 1100 caracteres. Se configura con `.IsEncrypted()` en EF (`EncryptedStringConverter`) |

- Al ser determinístico, sólo se puede buscar por igualdad (por ejemplo, socio por identificación).
- `SensitiveDataEncryptionMigrator` cifra en el seed los valores que aún estén en claro. Guarda un testigo de la clave en `Settings` (`Viamatica.EncryptionKeyCheck`); si la clave cambia, el Migrator aborta.
- **Perder `Encryption__Key` deja ilegibles los datos cifrados.** Debe ser la misma en API y Migrator.
- Las propiedades sensibles de los DTOs llevan `[DisableAuditing]`; `AuditLogSanitizer` y las reglas de `SensitiveDataRules` evitan que lleguen a los logs.

## Serilog y auditoría

Configuración común en `EntityFrameworkCore/Logging/ProjectLoggingConfigurator.cs`. Niveles en la sección `Serilog` de `appsettings.json`.

| Archivo (en `App:LogDirectory`, por defecto `App_Data/Logs`) | Contenido |
|---|---|
| `app-AAAAMMDD.log` | Errores, alertas, información general e inicios de sesión (categoría `Security`, registrados por `LogInManager`) |
| `audit-AAAAMMDD.json` | Creación, modificación y eliminación de entidades (categoría `Audit`), escrito por `EntityChangeLoggingInterceptor` al completar la unidad de trabajo, sin valores sensibles |

Rotación diaria, 30 archivos. Cada request lleva `X-Correlation-Id` (`CorrelationIdMiddleware`), que aparece en los eventos. En Docker los logs quedan en el volumen `apilogs`.

## Funciones SQL

Ocho scripts en [`db/StoreProcedure/`](db/StoreProcedure/README.md) (7 funciones y 1 procedimiento): código de turno, menú por usuario, bienvenida, indicadores del dashboard y cierre de sesiones de punto abandonadas. Se embeben en el proyecto EF y `StoredProcedureCreator` los aplica en cada seed (`CREATE OR REPLACE`). Se llaman con `SELECT` desde `IStoredProcedureExecutor`, detrás de puertos de dominio ([ADR-004](../docs/arquitectura/adr/ADR-004-funciones-postgresql-executor.md)). En las pruebas unitarias se reemplazan por fakes (`test/StarterKit.Project.Tests/Fakes`).

## Migraciones y seed

Migraciones en `src/StarterKit.Project.EntityFrameworkCore/Migrations`:

| Migración | Contenido |
|---|---|
| `Initial_PostgreSQL` | Tablas de ABP |
| `EncryptSensitiveColumns`, `WidenEncryptedColumns` | Columnas cifradas |
| `AddUserSessions` | Sesiones de usuario |
| `Gym_Domain` | Tablas del dominio, índices únicos y parciales, checks, `xmin` |

No se editan migraciones ya aplicadas. Para una nueva:

```bash
cd backend
dotnet ef migrations add NombreMigracion -p src/StarterKit.Project.EntityFrameworkCore -s src/StarterKit.Project.Web.Host
```

El seed (`EntityFrameworkCore/Seed/`) es idempotente y corre en el Migrator y al arrancar Web.Host:

- catálogos con Ids fijos;
- roles estáticos `Admin`, `Supervisor`, `Asesor`, con permisos sincronizados según `RolePermissionMatrix` (concede y revoca);
- menú y su asignación por rol;
- `administrador01` con la contraseña de `App__AdminPassword`;
- lockout 5 intentos / 900 s;
- funciones SQL;
- re-cifrado de datos en claro;
- datos demo opcionales (`App__SeedDemoData=true`).

## Variables de entorno

Los `appsettings*.json` versionados no tienen secretos. En local se usan `appsettings.Development.json` (ignorados, copiar de `appsettings.Development.example.json`); en Docker, `.env`. Tabla completa: [`docs/operacion/configuracion.md`](../docs/operacion/configuracion.md).

| Variable | Uso |
|---|---|
| `ConnectionStrings__Default` | PostgreSQL (API y Migrator) |
| `Authentication__JwtBearer__SecurityKey` | Firma HS256 |
| `Authentication__JwtBearer__EncryptionKey` | Cifrado de claims, 32 bytes en base64 |
| `Encryption__Key` | AES-256 de campos, 32 bytes en base64 (igual en API y Migrator) |
| `App__PassPhrase` | Frase de paso de ABP; sin ella el proceso no arranca |
| `App__AdminPassword` | Contraseña inicial de `administrador01` |
| `App__SeedDemoData`, `App__DemoUserPassword` | Datos y usuarios demo |
| `App__ServerRootAddress`, `App__ClientRootAddress`, `App__CorsOrigins` | URLs y CORS |
| `App__ForwardedHeaders__KnownNetworks` / `KnownProxies` | Proxies de confianza para `X-Forwarded-*` |
| `App__CommandTimeout` | Timeout de las funciones SQL (s) |
| `App__LogDirectory` | Carpeta de logs |
| `App__BusinessTimeZone` | Zona de negocio (por defecto America/Guayaquil) |
| `Smtp__Host`, `Smtp__Port`, `Smtp__UserName`, `Smtp__Password`, `Smtp__EnableSsl`, `Smtp__DefaultFromAddress` | Correo |
| `Kestrel__Endpoints__Http__Url` | Dirección de escucha (por defecto `https://localhost:44311/`) |

No usar `dotnet user-secrets`.

## Comandos

Desde `backend/`:

```bash
dotnet build StarterKit.Project.sln
dotnet test                                        # unitarias + integración (requiere Docker)
dotnet test test/StarterKit.Project.Tests          # sólo unitarias (InMemory)
dotnet test test/StarterKit.Project.IntegrationTests

cd src/StarterKit.Project.Migrator && dotnet run -- -q   # migraciones + seed + funciones SQL
cd src/StarterKit.Project.Web.Host && dotnet run         # API en https://localhost:44311, Swagger en /swagger
```

Si no se usa el perfil de `launchSettings.json`, definir `ASPNETCORE_ENVIRONMENT=Development`. Para otro puerto: `Kestrel__Endpoints__Http__Url=http://localhost:NNNN`.

**NSwag** (proxies del frontend): con la API corriendo en `https://localhost:44311`, ejecutar `frontend/nswag/refresh.bat`. Regenera `frontend/src/shared/service-proxies/service-proxies.ts`, que no se edita a mano. Un proxy nuevo se registra en `frontend/src/shared/service-proxies/service-proxy.module.ts`.

## Estructura

```
backend/
  StarterKit.Project.sln
  db/StoreProcedure/                       NN_fn_*.sql, NN_sp_*.sql + README
  src/
    StarterKit.Project.Core/
      App/{Modulo}/{Recurso}/              entidades, VO, managers, puertos
      App/Shared/                          Data, Domain, Logging, Security, Time, ValueObjects
      Authorization/                       PermissionNames, ProjectAuthorizationProvider, RolePermissionMatrix
      Localization/SourceFiles/            Project.xml, Project-es-EC.xml
    StarterKit.Project.Application/
      App/{Modulo}/{Recurso}/              I{Recurso}AppService, {Recurso}AppService, Dto/, MapProfile/
      App/Shared/                          Dto comunes, Import/
    StarterKit.Project.EntityFrameworkCore/
      EntityFrameworkCore/Configurations/{Modulo}/
      EntityFrameworkCore/Encryption/      cifrado de campos
      EntityFrameworkCore/Logging/         Serilog, interceptor de auditoría
      EntityFrameworkCore/Queries/         adaptadores Sql* de los puertos
      EntityFrameworkCore/Repositories/    StoredProcedureExecutor
      EntityFrameworkCore/Seed/            catálogos, roles, menú, admin, demo, funciones SQL
      EntityFrameworkCore/ValueConverters/
      Migrations/
    StarterKit.Project.Web.Core/           TokenAuth, Import, JWE, correlation id
    StarterKit.Project.Web.Host/           Startup, appsettings, Dockerfile
    StarterKit.Project.Migrator/           consola de migración, Dockerfile
  test/
    StarterKit.Project.Tests/              xUnit sobre InMemory, fakes de los puertos SQL
    StarterKit.Project.IntegrationTests/   xUnit + Testcontainers (postgres:16-alpine)
```
