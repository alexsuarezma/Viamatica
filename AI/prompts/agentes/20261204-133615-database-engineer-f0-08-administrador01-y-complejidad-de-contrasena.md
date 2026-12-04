# F0-08 administrador01 y complejidad de contraseña

- **Fecha:** 2026-12-04T18:36:15.312Z
- **Agente:** `database-engineer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F0-08** del tablero (`E:\9.4.2 - copia\AI\TABLERO.md`). Repo: `E:\9.4.2 - copia`. Lee `CLAUDE.md` y carga los skills `convenciones-proyecto`, `seguridad-y-logging` y `ddd-backend` antes de empezar. **Nunca imprimas secretos ni contraseñas** en tus mensajes ni en archivos versionados.

## Contexto
- ABP 9.4.1 single-tenant (`MultiTenancyEnabled = false`, todo corre en el tenant Default Id 1). Seeds en `backend/src/StarterKit.Project.***/` (`Host/HostRoleAndUserCreator.cs`, `Tenants/TenantRoleAndUserBuilder.cs`, `Host/DefaultSettingsCreator.cs`, `SeedHelper`). Corren en el Migrator y al arrancar Web.Host.
- Hoy se siembra `admin` / `123qwe` (también `User.DefaultPassword = "***"` en Core). El usuario decidió reemplazarlo por **`administrador01`** con contraseña tomada de configuración **`App:AdminPassword`** (variable `App__AdminPassword`).
- Reglas vigentes (`***.cs`): usuario 10–24, empieza con letra, ≥2 dígitos, sólo "." como especial; contraseña 10–30 con mayúscula, minúscula, dígito y carácter especial, sin espacios. `administrador01` cumple la regla de usuario.
- Devops ya movió secretos a `appsettings.Development.json` (ignorado por git) en Web.Host y Migrator, con `appsettings.Development.example.json` versionados y `E:\9.4.2 - copia\.env.example` (ya incluye `App__AdminPassword`). Ver `docs/operacion/configuracion.md`.
- Tu IIS Express del usuario bloquea `src/StarterKit.Project.Web.Host/bin`: no compiles la solución completa; compila por proyecto y Web.Host con `-o "C:\Users\fsuarez\AppData\Local\Temp\claude\s\824942194379\scratchpad\webhost-build"`. Errores de copia MSB3021/MSB3027 no cuentan.

## Qué hacer
1. **Usuario administrador** (seed idempotente):
   - Nombre en una constante de Core (p. ej. `StaticUserNames.Admin = "administrador01"` junto a `StaticRoleNames`; puedes crear ese archivo en `Core/Authorization/Roles` o `Users`), y úsala en lugar de `AbpUserBase.AdminUserName` en seeds y donde el código propio la use.
   - Contraseña desde `IConfiguration`/`IAppConfigurationAccessor` → `App:AdminPassword`. Debe cumplir `UserValidationRules.IsValidPassword`; si no está definida o no cumple, el seed falla con un mensaje claro (sin mostrar el valor). Excepción: el módulo de tests (`backend/test/StarterKit.Project.Tests`) usa una contraseña de prueba fija válida.
   - Idempotencia: si `administrador01` no existe y existe el antiguo `admin` del tenant Default, **renómbralo** a `administrador01` (conserva Id y roles) y fija la contraseña configurada; si no existe ninguno, créalo; si ya existe `administrador01`, no toques su contraseña.
   - Aplica lo mismo al usuario host si el seed host sigue creando uno (con multi-tenancy desactivado evalúa si el admin host sigue siendo necesario; documenta la decisión en tu reporte).
   - Agrega `App:AdminPassword` a los `appsettings.Development.json` locales (Web.Host y Migrator) con un valor **nuevo generado** que cumpla la regla, y el placeholder correspondiente en los `appsettings.Development.example.json` y `appsettings.json` versionados. No lo imprimas; en el reporte indica sólo en qué archivo quedó.
   - Reemplaza `User.DefaultPassword = "***"` si sigue en uso por algo que no cumpla la regla (o elimínalo si no tiene usos).
2. **Complejidad de contraseña de ABP/Identity alineada** a la regla (longitud mínima 10, requiere mayúscula, minúscula, dígito y no alfanumérico) en `DefaultSettingsCreator` (settings `AbpZeroSettingNames.UserManagement.PasswordComplexity.*`, agregar si no existe y actualizar si tiene el valor por defecto de la plantilla), para que `UserManager` no acepte contraseñas más débiles que `UserValidationRules`.
3. **Tests:** `ProjectTestBase` (y helpers de login) usan `AbpUserBase.AdminUserName`; actualízalos a la nueva constante para que la suite siga verde. No agregues tests nuevos salvo uno que verifique que el seed crea `administrador01` con rol Admin.
4. Busca en `frontend/src` si el login precarga `admin`/`123qwe` u otro valor por defecto y **sólo repórtalo** (no edites el frontend).

## Verificación
- Compilación por proyecto sin errores CS.
- `dotnet test backend/test/StarterKit.Project.Tests` verde (reporta conteos).
- Si PostgreSQL local responde con la cadena de `Migrator/appsettings.Development.json`: `cd backend/src/StarterKit.Project.Migrator && dotnet run -- -q` **dos veces**, y verifica (consulta SQL de sólo lectura, sin imprimir hashes) que existe `administrador01` en el tenant 1 con rol Admin y que no hay duplicados. Si no responde, repórtalo como no verificado.

## Restricciones
- Tocas: `EntityFrameworkCore/**` (seeds), la constante en Core, `User.DefaultPassword`, appsettings (sólo la clave `App:AdminPassword`), `backend/test/**` en lo mínimo para mantener la suite. Nada de `frontend/`, `docs/`, `.claude/`, `AI/`.
- Nada de git commit/push.

## Reporte final (formato de tu definición de rol)
Incluye: decisión sobre el admin host, dónde quedó configurada la contraseña de desarrollo (archivo, no valor), resultado del Migrator ×2, conteos de tests y lo encontrado en el frontend.
