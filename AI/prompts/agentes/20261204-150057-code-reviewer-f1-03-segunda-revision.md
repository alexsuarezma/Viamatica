# F1-03 segunda revisión

- **Fecha:** 2026-12-04T20:00:57.153Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Segunda revisión de **F1-03** (JWE, UserSession, Logout, revocación, Swagger bearer) del proyecto Viamatica. Worktree sin commitear: `E:\9.4.2 - copia\.claude\worktrees\agent-a836bef33d297c415` (base `developer`): `git -C "<worktree>" status --short` / `diff`. Carga tus skills; lee `CLAUDE.md`, `docs/arquitectura/adr/ADR-003-*.md`.

Primera pasada pediste 4 bloqueantes. El autor reporta:
1. JWS plano: nuevo `Web.Core/.../JwtTokenValidation.cs` (ValidAlgorithms HS256/A256KW/A256CBC-HS512, RequireSignedTokens, `IsEncrypted` exige `InnerToken != null`); `OnTokenValidated` hace `Fail("TokenNotEncrypted")` + Warning Security; tests (JWS plano, alg:none, HS384).
2. `UserSessionManager`: `Begin(RequiresNew)` en Start/End/Revoke/RevokeAll/IsRevoked, invalidación de caché tras `CompleteAsync`; expiración absoluta 1 min por entrada (`SetAsync(..., slidingExpireTime: null, absoluteExpireTime: UtcNow+1min)`) porque `DefaultAbsoluteExpireTime` de ABP es un instante; `GetAllListAsync`.
3. EF: sólo `DbSet<UserSession>` (la migración la hará el DBA antes de integrar; no lo cuentes como bloqueante de esta revisión, sí verifica la especificación reportada).
4. `CannotRevokeOwnSession` movida a `UserSessionManager.RevokeAsync(sessionId, byUserId, currentJti)`; `UserSessionConsts.JtiClaimType = "jti"` (con test que lo iguala a `JwtRegisteredClaimNames.Jti`, porque Application no referencia IdentityModel); `UserSessionAppService_Tests` por interfaz (permisos, propia sesión, filtros).
No bloqueantes: UTF-8 con BOM; quitado `Touch`/`LastActivityTime`; SignalR `enc_auth_token` inválido → Fail + Warning.

Verifica que estén realmente resueltos y sin regresiones. Atención especial: ¿`RequiresNew` en `StartAsync` dentro de `Authenticate` crea problemas (p. ej. sesión persistida aunque el login luego falle, o deadlocks con la UoW externa)? ¿La validación en `OnTokenValidated` sigue sin consultar BD en cada request (sólo en cache miss)? Ejecuta `dotnet build backend/StarterKit.Project.sln` y `dotnet test backend/test/StarterKit.Project.Tests` en el worktree. NO leas ni imprimas los `appsettings.Development.json`. Veredicto con el formato de tu rol.
