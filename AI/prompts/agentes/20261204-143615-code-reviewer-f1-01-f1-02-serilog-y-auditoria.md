# F1-01+F1-02 Serilog y auditoría

- **Fecha:** 2026-12-04T19:36:15.581Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Revisa las tareas **F1-01 + F1-02** (Serilog, correlation id, interceptor de CUD, logs de login) del proyecto Viamatica. Los cambios están **sin commitear** en el worktree `E:\9.4.2 - copia\.claude\worktrees\agent-ab5be068601b3bd6a` (rama `worktree-agent-ab5be068601b3bd6a`, base `developer`): usa `git -C "<worktree>" status --short` y `git -C "<worktree>" diff` + archivos nuevos. Carga tus skills y lee `CLAUDE.md` y `AI/PLAN-DESARROLLO.md` §4.

Resumen del autor: Serilog reemplaza log4net (Core `App/Shared/Logging/*`: `SensitiveDataAttribute`, `SensitiveDataRules`, `SensitiveDataDestructuringPolicy`, `LogCategories`, `ProjectLoggingConfigurator`); sinks armados en código (app-.log todo salvo Audit, audit-.json sólo Audit); `EntityChangeLoggingInterceptor` (EF) registrado en `ProjectEntityFrameworkModule` vía `AddInterceptors`; `CorrelationIdMiddleware` (Web.Core) con validación de formato; override de `LoginManager.SaveLoginAttemptAsync`; Program/Startup de Web.Host y Migrator; `App:LogDirectory` nuevo; 8 tests nuevos (63/0).

Foco: que **ningún dato sensible** (correo, identificación, contraseñas, hashes, tokens, SecurityStamp, valores `enc:v1:`) termine en logs; que el interceptor nunca rompa un `SaveChanges` ni duplique entradas; correcta integración Castle/ABP → Serilog (que los `Logger` de ABP sigan funcionando); configuración por appsettings y por variables de entorno; Migrator con logs; nada de log4net residual; DDD/convenciones (¿es correcto que Serilog viva en Core?).

Ejecuta en el worktree: `dotnet build backend/StarterKit.Project.sln` y `dotnet test backend/test/StarterKit.Project.Tests`. No imprimas secretos. Veredicto con el formato de tu rol.
