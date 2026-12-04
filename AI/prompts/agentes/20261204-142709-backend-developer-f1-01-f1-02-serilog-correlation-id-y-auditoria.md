# F1-01+F1-02 Serilog, correlation id y auditoría

- **Fecha:** 2026-12-04T19:27:09.462Z
- **Agente:** `backend-developer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tareas **F1-01 + F1-02** (Fase 1) del proyecto Viamatica. Trabajas en un **worktree aislado** del repo (rama base `developer`). No hagas commit ni push: deja los cambios en el worktree y reporta su ruta; el Tech Lead integra. Lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §4 y carga los skills `convenciones-proyecto`, `seguridad-y-logging`, `ddd-backend`. Nunca imprimas secretos. Si necesitas configuración local para ejecutar, copia los `appsettings.Development.json` desde el repo principal `E:\9.4.2 - copia\backend\src\StarterKit.Project.Web.Host\` y `...\Migrator\` a tu worktree (están ignorados por git; no los agregues).

## F1-01 — Serilog + correlation id (reemplaza log4net)
- Paquetes en Web.Host y Migrator: `Serilog.AspNetCore`, `Serilog.Settings.Configuration`, `Serilog.Sinks.Console`, `Serilog.Sinks.File`, `Serilog.Formatting.Compact`, `Serilog.Enrichers.Environment`/`Thread` si los necesitas, y `Castle.Core-Serilog` 5.1.1 con `Abp.Castle` para que el `ILogger` de ABP/Castle escriba en Serilog (`f.LogUsing(new SerilogFactory(Log.Logger))` donde hoy se usa `UseAbpLog4Net`). Quita `Abp.Castle.Log4Net`, `log4net.config` y referencias.
- Configuración en la sección `Serilog` de `appsettings.json` (niveles por namespace: Microsoft/EF en Warning). Sinks: consola; `App_Data/Logs/app-.log` (rolling diario, retención 30); `App_Data/Logs/audit-.json` (CompactJsonFormatter) **sólo** eventos con propiedad `LogCategory = "Audit"` (sub-logger con filtro). Opcional `security-.log` para `LogCategory = "Security"` o dejarlo en app-.log con la propiedad.
- `UseSerilogRequestLogging` (sin cuerpos), enriquecido con `CorrelationId`, `UserId`, `TenantId`, `ClientIp`.
- `CorrelationIdMiddleware` (Web.Core): lee `X-Correlation-Id` o genera uno, lo devuelve en la respuesta y lo pone en `LogContext`. CORS: exponer la cabecera.
- Bootstrap logger en `Program.cs` para errores de arranque; `Log.CloseAndFlush()`.
- Política de destructuring que enmascare propiedades con atributo `[SensitiveData]` (créalo en Core, p. ej. `***.cs`) y nombres sensibles (`Password`, `EmailAddress`, `Identification`, `Token`, `ResetCode`).
- Migrator: logger de consola + archivo con Serilog.

## F1-02 — CUD de entidades y logins
- `EntityChangeLoggingInterceptor : SaveChangesInterceptor` registrado en el `DbContext` (como es infraestructura EF, **sólo** puedes tocar `ProjectDbContext`/`DbContextOptionsConfigurer` para registrar el interceptor; no cambies modelo ni migraciones). Registra por cada entidad Added/Modified/Deleted (incluye borrado lógico: `IsDeleted` false→true se registra como Delete): `LogCategory=Audit`, acción, tipo de entidad, Id, usuario (`IAbpSession`), tenant, propiedades modificadas (**nombres**, y valores sólo si no son sensibles: excluye propiedades con `[SensitiveData]`, `[DisableAuditing]` y nombres sensibles; nunca `Password`, `PasswordHash`, `SecurityStamp`, `EmailAddress`, `NormalizedEmailAddress`, `Identification`, tokens). Plantilla estructurada `"{Action} {EntityType} {EntityId} por {UserId}"`. Excluye tablas ruidosas de ABP (AuditLogs, Settings? decide y documenta).
- Logins: override de `LogInManager.SaveLoginAttemptAsync` (o el punto adecuado) → `LogCategory=Security`, Information si éxito / Warning si falla, con usuario (nombre de usuario, no correo), resultado, IP, cliente; nunca contraseñas. Bloqueo por intentos → Warning Security.
- `UserFriendlyException` → Warning (configura el nivel de log de excepciones de usuario en ABP si hace falta).

## Verificación
- `dotnet build` de la solución (en tu worktree no hay bloqueo de IIS Express) y `dotnet test backend/test/StarterKit.Project.Tests` en verde.
- Arranca Web.Host en tu worktree (puerto alterno: `Kestrel__Endpoints__Http__Url=http://localhost:5201`), haz un login correcto y uno incorrecto contra `/api/TokenAuth/Authenticate` (usuario `administrador01`; la contraseña está en `appsettings.Development.json`, no la imprimas), crea/edita un rol vía API y verifica: `app-*.log` con los logins y la request, `audit-*.json` con el CUD **sin datos sensibles**, cabecera `X-Correlation-Id` en la respuesta. Muestra 2-3 líneas de ejemplo de cada archivo (sin secretos).
- Agrega tests unitarios del interceptor (enmascarado de sensibles) y del middleware si es razonable.

Reporte con el formato de tu rol, incluyendo la ruta del worktree y la rama.
