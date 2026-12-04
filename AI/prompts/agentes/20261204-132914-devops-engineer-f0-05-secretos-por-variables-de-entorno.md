# F0-05 secretos por variables de entorno

- **Fecha:** 2026-12-04T18:29:14.480Z
- **Agente:** `devops-engineer`
- **Modelo (override):** sonnet
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Eres el agente **devops-engineer** del equipo del proyecto Viamatica (repo en `E:\9.4.2 - copia`). Antes de nada lee y sigue tu definición de rol: `E:\9.4.2 - copia\.claude\agents\devops-engineer.md`. Lee `E:\9.4.2 - copia\CLAUDE.md` y el skill `E:\9.4.2 - copia\.claude\skills\seguridad-y-logging\SKILL.md` (con Read).

**Regla de oro: nunca imprimas valores de secretos** (cadenas de conexión, contraseñas, claves) en tus mensajes, reportes ni en archivos versionados. Si necesitas inspeccionar un JSON, muestra claves y longitudes, no valores.

Contexto: backend ABP 9.4.1 / .NET 8 / PostgreSQL en `E:\9.4.2 - copia\backend`. Hoy `backend/src/StarterKit.Project.Web.Host/appsettings.json` (es JSON con comentarios), `appsettings.Staging.json` y `backend/src/StarterKit.Project.Migrator/appsettings.json` están **versionados con credenciales reales** (cadena de conexión con contraseña, `Authentication:JwtBearer:SecurityKey`, etc.). `ProjectConsts.DefaultPassPhrase` (en `backend/src/StarterKit.Project.Core/ProjectConsts.cs`) tiene valores distintos en DEBUG y RELEASE y se usa en `ProjectCoreModule` para `SettingEncryptionConfiguration.DefaultPassPhrase` y `SimpleStringCipher.DefaultPassPhrase`. El `.gitignore` raíz ya ignora `**/appsettings.Development.json` y `.env`.

## Tarea F0-05 — secretos fuera de archivos versionados

1. **Mover credenciales a configuración local ignorada** sin romper el entorno del desarrollador:
   - Crea `appsettings.Development.json` (ignorado por git) en Web.Host y en Migrator con los valores **actuales** (para que el desarrollo local siga funcionando: `ASPNETCORE_ENVIRONMENT=Development` en `launchSettings.json` de Web.Host; revisa cómo el Migrator carga su configuración — usa `AppConfigurations.Get(...)` de ABP con environment; asegúrate de que el Migrator también lea `appsettings.Development.json` y variables de entorno en desarrollo).
   - Deja en los `appsettings.json`/`appsettings.Staging.json` versionados las claves con valor vacío o placeholder evidente (`""` o `"<definir por variable de entorno>"`), conservando la estructura y los valores no secretos (URLs locales, CORS, etc.).
   - Crea `appsettings.Development.example.json` (versionado) en Web.Host y Migrator con la misma estructura y placeholders.
2. **Variables de entorno**: confirma que la configuración ABP (`AppConfigurations.Get` / `WebHost` builder) lee variables de entorno con `__` (ASP.NET Core lo hace por defecto; verifica el Migrator). Crea `E:\9.4.2 - copia\.env.example` (raíz, para docker compose futuro) con: `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`, `ConnectionStrings__Default`, `Authentication__JwtBearer__SecurityKey`, `Authentication__JwtBearer__EncryptionKey`, `Encryption__Key`, `App__PassPhrase`, `App__AdminPassword`, `App__ServerRootAddress`, `App__ClientRootAddress`, `App__CorsOrigins`, `Smtp__Host`, `Smtp__Port`, `Smtp__UserName`, `Smtp__Password`, `Smtp__EnableSsl`, `Smtp__DefaultFromAddress` — todos con placeholders y un comentario de qué son y cómo generarlos (p. ej. `openssl rand -base64 32`).
3. **`App:PassPhrase` desde configuración**: el passphrase deja de depender de `#if DEBUG`. Debe leerse de configuración (`App:PassPhrase`, sobreescribible por `App__PassPhrase`) en un punto donde la configuración ya esté disponible (p. ej. `PreInitialize` del módulo Web.Core/Web.Host y del Migrator, vía `IAppConfigurationAccessor`/`AppConfigurations`), con un valor de desarrollo sólo en `appsettings.Development.json`. Si no hay valor configurado fuera de Development, falla al arrancar con un mensaje claro. Mantén `ProjectConsts.DefaultPassPhrase` sólo si algo lo necesita como fallback de tests (`StarterKit.Project.Tests` usa InMemory; asegúrate de que los tests sigan funcionando — si hace falta, configura un passphrase de prueba en el módulo de tests).
4. Documenta brevemente en `E:\9.4.2 - copia\docs\operacion\configuracion.md` (crea la carpeta) la lista de variables, para qué sirve cada una, cuáles son obligatorias y cómo preparar el entorno local (copiar el example a `appsettings.Development.json`). Sin valores reales.
5. En tu reporte, recuerda que las credenciales que ya estaban en el commit `0af74fa` **deben rotarse** (no reescribas historial).

## Verificación obligatoria
- `cd "E:\9.4.2 - copia\backend" && dotnet build StarterKit.Project.sln` sin errores.
- `dotnet test test/StarterKit.Project.Tests` — reporta el resultado (hay al menos un test que ya fallaba antes por reglas de usuario: `CreateUser_Test`; no lo arregles, otro agente lo hace; sólo confirma que no introduces fallos nuevos).
- Verifica que el Web.Host arranca con la configuración de Development (puedes ejecutarlo en segundo plano unos segundos y comprobar que responde `https://localhost:44311/swagger` o el puerto de launchSettings, luego deténlo), **sin imprimir secretos**. Si PostgreSQL local no está disponible, repórtalo.
- `git -C "E:\9.4.2 - copia" status --short` y confirma que ningún `appsettings.Development.json` aparece como archivo a versionar.

## Restricciones
- Tocas: appsettings*, launchSettings, `Program.cs`/`Startup.cs`/módulos sólo en lo necesario para configuración y passphrase, `ProjectConsts.cs`, `.env.example`, `docs/operacion/`. Nada de lógica de negocio, ni `frontend/`, ni `.claude/`, ni `AI/`.
- Otros agentes trabajan en paralelo en `frontend/` y `docs/` (no en `backend/`).
- Nada de git commit/push.

## Reporte final (obligatorio, como tu último mensaje)
```
## Resultado F0-05 — Estado: DONE | PARTIAL | BLOCKED
Archivos tocados: …
Variables de entorno nuevas: …
Verificación: dotnet build → … · dotnet test → … · arranque Web.Host → … · git status (sin secretos) → …
Pendientes / riesgos: (incluye la rotación de credenciales)
```
