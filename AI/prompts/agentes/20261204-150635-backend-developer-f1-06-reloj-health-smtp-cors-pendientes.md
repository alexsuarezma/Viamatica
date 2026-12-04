# F1-06 reloj, health, SMTP, CORS + pendientes

- **Fecha:** 2026-12-04T20:06:35.524Z
- **Agente:** `backend-developer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F1-06** del proyecto Viamatica (modo ahorro: sé directo, reporte breve con la plantilla de tu rol). Worktree aislado; verifica que tu HEAD incluya el commit `1078724` (rama `feat/F1-transversales`); si no, haz `git merge feat/F1-transversales` antes de empezar. Sin commit ni push. Lee `CLAUDE.md` y `AI/PLAN-DESARROLLO.md` §4. Copia los `appsettings.Development.json` de `E:\9.4.2 - copia\.claude\worktrees\agent-a5c2228e92c51c739\backend\src\StarterKit.Project.Web.Host\` y `...\Migrator\` (tienen las claves con las que está cifrada la BD local; no los imprimas ni agregues). OJO: la tabla `UserSessions` aún no tiene migración (la hará el DBA después), así que no podrás probar el login contra PostgreSQL; prueba lo tuyo con tests y con endpoints anónimos.

## F1-06
- `IBusinessClock` (Core `App/Shared/Time/`): `Now` (America/Guayaquil, con `TimeZoneInfo` y fallback `SA Pacific Standard Time` en Windows), `Today` (`DateOnly`), `TimeZoneId` configurable `App:BusinessTimeZone`. Implementación `BusinessClock` + fake controlable en tests.
- `/health` con `AddHealthChecks().AddNpgSql(connectionString)` (paquete `AspNetCore.HealthChecks.NpgSql`, MIT) → `MapHealthChecks("/health")` anónimo, respuesta JSON mínima sin detalles internos.
- SMTP por configuración: `Smtp:{Host,Port,UserName,Password,EnableSsl,DefaultFromAddress,DefaultFromDisplayName}` aplicados a los settings de ABP (`EmailSettingNames`) al arrancar si vienen definidos (así Mailpit funciona en Docker). Nunca loguees la contraseña.
- CORS por env: `App:CorsOrigins` (lista separada por coma) ya existe; asegúrate de que salga de configuración/variables y exponga `X-Correlation-Id`.

## Pendientes de revisiones (aplica)
- `UserSessionManager.StartAsync`: usa la UoW del llamador (no `RequiresNew`) para que la sesión sea atómica con el login; End/Revoke/RevokeAll/IsRevoked siguen con RequiresNew.
- `TokenAuthController`: la expiración de la sesión debe ser la misma del token (que `AccessTokenFactory.Create` devuelva `Expires`).
- `UserSessionAppService`: `Sorting` sólo de una lista blanca de campos; igual en `UserAppService` (quita `EmailAddress` del orden, porque es texto cifrado).
- `JwtTokenValidation_Tests`: afirma `IsValid.ShouldBeTrue()` antes de `IsEncrypted == false`.
- `AbpLoginResultTypeHelper`: no incluyas el usuario/correo en el mensaje de error.
- `EntityChangeLoggingInterceptor`: si la UoW no es transaccional (`Options.IsTransactional == false`), escribe de inmediato.
- `Startup` (forwarded headers): por defecto confía sólo en loopback; valida `KnownProxies/KnownNetworks` al arrancar con error claro.
- `Migrator/Program.cs`: devuelve exit code 1 en error sin relanzar.
- Localización (ambos XML) para lo nuevo.

Verifica: `dotnet build` de la solución y `dotnet test` en verde; arranca Web.Host en `http://localhost:5206` y comprueba `GET /health` = 200 y la cabecera CORS con un `Origin` permitido. Detén tu proceso por PID (nunca `taskkill /IM`). Si el disco C: está lleno, usa `TEMP`/`TMP` en `E:\tmp`.
