# F0-06 limpieza, tests y auto-registro

- **Fecha:** 2026-12-04T18:32:54.481Z
- **Agente:** `backend-developer`
- **Modelo (override):** sonnet
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Eres el agente **backend-developer** del equipo del proyecto Viamatica (repo en `E:\9.4.2 - copia`). Antes de nada lee y sigue tu definición de rol: `E:\9.4.2 - copia\.claude\agents\backend-developer.md`. Lee `E:\9.4.2 - copia\CLAUDE.md` y los skills (con Read, no con la herramienta Skill): `E:\9.4.2 - copia\.claude\skills\convenciones-proyecto\SKILL.md`, `...\ddd-backend\SKILL.md`, `...\seguridad-y-logging\SKILL.md`.

Contexto: backend ABP 9.4.1 / .NET 8 / PostgreSQL en `E:\9.4.2 - copia\backend` (solución `StarterKit.Project.sln`). Otro agente (devops) acaba de mover los secretos a `appsettings.Development.json` (ignorado) y el passphrase a configuración: no toques appsettings ni `PassPhraseConfigurer`. **Nunca imprimas secretos.**

**Bloqueo conocido de compilación:** el usuario tiene IIS Express abierto con el Web.Host, así que `dotnet build` de la solución completa falla al copiar DLLs a `src/StarterKit.Project.Web.Host/bin`. No cierres IIS Express. Compila así:
- cada proyecto que no sea Web.Host normalmente (`dotnet build src/StarterKit.Project.Core`, `…Application`, `…EntityFrameworkCore`, `…Web.Core`, `…Migrator`, `test/StarterKit.Project.Tests`);
- Web.Host con salida temporal: `dotnet build src/StarterKit.Project.Web.Host -o "C:\Users\fsuarez\AppData\Local\Temp\claude\s\824942194379\scratchpad\webhost-build"`.
Los errores que valen son los de compilación (CS*), no los MSB3021/MSB3027 de copia.

## Tarea F0-06 — limpieza del backend y base de pruebas

1. **LangVersion:** quita `<LangVersion>7.2</LangVersion>` de `src/StarterKit.Project.Web.Core/StarterKit.Project.Web.Core.csproj` y `src/StarterKit.Project.Web.Host/StarterKit.Project.Web.Host.csproj` (debe quedar la versión por defecto de .NET 8). Corrige lo que eso destape.
2. **Borrar restos acordados con el usuario** (verifica primero qué referencia a cada uno y que no esté en uso):
   - `backend/test/StarterKit.Project.Web.Tests` (proyecto roto; quítalo también de la `.sln` si figura),
   - `backend/build/` (scripts que apuntan a `../angular`),
   - `backend/docker/ng` (lo reemplazará un `docker-compose.yml` en la raíz en F1-07; si hay otras carpetas en `backend/docker` que dependan de ella, repórtalo),
   - `rename.ps1` (búscalo en el repo),
   - `backend/src/StarterKit.Project.Core/App/Cash` (carpeta vacía),
   - `Debugging/DebugHelper.cs` sólo si quedó sin usos tras el cambio de passphrase.
3. **Desactivar el auto-registro:** elimina `Register` de `IAccountAppService`/`AccountAppService` y sus DTOs (`RegisterInput`, `RegisterOutput`) si nadie más los usa; cualquier setting/flag de "self registration" que quede huérfano; claves de localización exclusivas del registro pueden quedarse (no rompen nada). Los usuarios sólo los crean Admin y Supervisor (eso llega en F3-02). El frontend quita su pantalla en otra tarea; no toques `frontend/`.
4. **Filtro de usuarios:** en `UserAppService` quita `EmailAddress.Contains(...)` del filtro de búsqueda (el correo va a quedar cifrado y sólo admite igualdad); deja el filtro por `UserName`, `Name`, `Surname`.
5. **Tests:**
   - `CreateUser_Test` falla porque usa `john.nash`/`123qwe`, que ya no cumplen las reglas de `UserValidationRules` (usuario 10–24, empieza con letra, ≥2 dígitos, sólo "." como especial; contraseña 10–30 con mayúscula, minúscula, dígito y especial, sin espacios). Corrígelo con datos válidos.
   - Nuevo `test/StarterKit.Project.Tests/Authorization/UserValidationRules_Tests.cs` con `[Theory]`/`[InlineData]`: usuarios válidos e inválidos (corto, largo, empieza con dígito, 1 dígito, carácter especial distinto de ".", espacios) y contraseñas válidas e inválidas (cada requisito faltante, espacios, 9 y 31 caracteres).
   - Tests de `UserAppService` que validen que crear un usuario con nombre o contraseña inválidos lanza `UserFriendlyException`.
   - Revisa que el test omitido (`Skip`) tenga una razón válida; si se omitía por algo ya corregido, reactívalo.
6. Busca otros usos de `123qwe` en tests y actualízalos a contraseñas válidas (el usuario admin sembrado se renombra en otra tarea F0-08: no cambies seeds ni `EntityFrameworkCore/`).

## Verificación obligatoria
- Compilación de todos los proyectos como se indica arriba, sin errores CS.
- `dotnet test test/StarterKit.Project.Tests` → todos en verde (reporta conteos).

## Restricciones
- No tocas `EntityFrameworkCore/` (seeds, migraciones, DbContext), appsettings, `frontend/`, `docs/`, `.claude/` ni `AI/`.
- Nada de git commit/push.

## Reporte final (obligatorio, como tu último mensaje)
```
## Resultado F0-06 — Estado: DONE | PARTIAL | BLOCKED
Archivos tocados / borrados: …
Contratos cambiados: (p. ej. AccountAppService.Register eliminado) — ¿requiere regenerar NSwag? sí/no
Necesito del database-engineer: …
Verificación: compilación por proyecto → … · dotnet test → N superados / M fallidos / K omitidos
Pendientes / riesgos: …
```
