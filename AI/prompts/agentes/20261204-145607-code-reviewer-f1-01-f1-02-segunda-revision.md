# F1-01+F1-02 segunda revisión

- **Fecha:** 2026-12-04T19:56:07.052Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Segunda revisión de **F1-01 + F1-02** (Serilog, correlation id, auditoría CUD, logs de login) del proyecto Viamatica. Worktree sin commitear: `E:\9.4.2 - copia\.claude\worktrees\agent-ab5be068601b3bd6a` (base `developer`). Usa `git -C "<worktree>" status --short` / `diff`. Carga tus skills; lee `CLAUDE.md` y `AI/PLAN-DESARROLLO.md` §4.

En la primera pasada pediste:
- Bloqueante 1: la auditoría se escribía antes del commit de la UoW → ahora `EntityChangeLoggingInterceptor` usa `ICurrentUnitOfWorkProvider` y escribe en `uow.Completed` (descarta en Failed/Disposed); tests con UoW sustituta (NSubstitute).
- Bloqueante 2: `Setting.Value` sensible → se omite si el nombre del setting es sensible o vacío; `ProviderKey`, `ClaimValue`, `Jti` agregados a `SensitiveNameFragments`; test con `...Smtp.Password`.
- No bloqueantes aplicados: `ProjectLoggingConfigurator` y `SensitiveDataDestructuringPolicy` movidos a `EntityFrameworkCore/Logging` (paquetes de sinks al csproj EF); rama `IsLockedOutAsync` eliminada + `LogInManager_Tests`; propiedades con `EncryptedStringConverter` (por nombre de tipo) tratadas como sensibles; `App:LogDirectory` contra `AppContext.BaseDirectory`; un solo `CloseAndFlush`; BOM restaurado; `UseForwardedHeaders` primero en el pipeline con `App:ForwardedHeaders:{KnownProxies,KnownNetworks}` (vacío ⇒ rangos privados + loopback).

Verifica que los bloqueantes estén realmente resueltos (el escenario de UoW revertida no debe dejar eventos Audit; considera también UoW anidadas/`Begin()` que se unen a la externa y el caso RequiresNew), que no se hayan introducido regresiones, y evalúa el riesgo de confiar en todos los rangos privados para `X-Forwarded-For`. Ejecuta `dotnet build backend/StarterKit.Project.sln` y `dotnet test backend/test/StarterKit.Project.Tests` en el worktree. No imprimas secretos. Veredicto con el formato de tu rol.
