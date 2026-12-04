# G0 correcciones del seed del administrador

- **Fecha:** 2026-12-04T18:58:17.781Z
- **Agente:** `database-engineer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Correcciones del **gate G0** sobre tu tarea F0-08 (seed de `administrador01`), pedidas por el code-reviewer. Repo `E:\9.4.2 - copia`. Carga `convenciones-proyecto` y `seguridad-y-logging`. **Nunca imprimas secretos.** El IIS Express del usuario bloquea `Web.Host/bin`: compila por proyecto (Web.Host con `-o "C:\Users\fsuarez\AppData\Local\Temp\claude\s\824942194379\scratchpad\webhost-build"`); MSB3021/MSB3027 no cuentan.

## Bloqueante — pruebas de las reglas del seed
En `backend/test/StarterKit.Project.Tests/Users/AdminSeed_Tests.cs` (hoy sólo prueba la creación) agrega pruebas para `TenantRoleAndUserBuilder` / `HostRoleAndUserCreator`:
- (a) Re-ejecutar el seed no cambia `Password` ni `SecurityStamp` de un `administrador01` existente aunque la contraseña configurada sea otra o `null`.
- (b) Un `admin` legado del tenant 1 se renombra a `administrador01` conservando el Id y con rol Admin.
- (c) Si hay que crear o renombrar y `App:AdminPassword` falta o no cumple `UserValidationRules`, se lanza `InvalidOperationException` (el mensaje no contiene el valor).
- (d) `HostRoleAndUserCreator` desactiva el `admin` host existente.
Si para probarlos necesitas inyectar la contraseña en vez de leerla de disco, haz ese refactor (ver siguiente punto).

## No bloqueantes a corregir ahora
1. `EntityFrameworkCore/…/Seed/AdminPasswordProvider.cs`: hoy lee `AppContext.BaseDirectory` con un entorno que por defecto es Development; en Web.Host sin `ASPNETCORE_ENVIRONMENT` el seed leería un archivo distinto al del host. Haz que la contraseña llegue desde la **configuración del proceso que corre el seed** (p. ej. `IAppConfigurationAccessor.Configuration["App:AdminPassword"]` resuelto en el módulo EF/Migrator/Web.Host y pasado a `SeedHelper`), de forma testeable.
2. `TenantRoleAndUserBuilder`: al renombrar el `admin` legado, regenera el `SecurityStamp` (tenía la contraseña pública de la plantilla). Documenta en un comentario que un `administrador01` borrado lógicamente o inactivo no se restaura automáticamente.
3. `backend/test/StarterKit.Project.Tests/ProjectTestBase.cs`: `LoginAsHostAdmin()` busca un usuario host que ya no existe; elimínalo junto con el test `[MultiTenantFact]` que lo usa (multi-tenancy está desactivado), y revisa si `MultiTenantFactAttribute` queda sin usos (si es así, bórralo).
4. `DefaultSettingsCreator.cs` ~línea 40: espacios sobrantes.
5. `backend/src/StarterKit.Project.Migrator/StarterKit.Project.Migrator.csproj`: el patrón `appsettings.*.json` copia el Development a la salida (útil en local), pero no debe publicarse: agrega para `appsettings.Development.json` `CopyToPublishDirectory="Never"` (y lo mismo en el csproj de Web.Host si publica ese archivo; verifica con `dotnet publish -o` al scratchpad que `appsettings.Development.json` NO aparece en la salida publicada de ninguno de los dos).

## Verificación
- Compilación por proyecto sin errores CS; `dotnet test backend/test/StarterKit.Project.Tests` verde (reporta conteos; el omitido de multi-tenant debería desaparecer).
- Migrator una vez más (`cd backend/src/StarterKit.Project.Migrator && dotnet run -- -q`) sin errores y sin cambios en `administrador01`.

Sin commits. Reporte con el formato de tu rol.
