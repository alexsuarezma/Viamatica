# F1-03 JWE, UserSession y Logout

- **Fecha:** 2026-12-04T19:38:56.711Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Revisa la tarea **F1-03** (JWT con claims cifrados JWE, `UserSession`, Logout real, revocación, bearer en Swagger) del proyecto Viamatica. Cambios **sin commitear** en el worktree `E:\9.4.2 - copia\.claude\worktrees\agent-a836bef33d297c415` (rama `worktree-agent-a836bef33d297c415`, base `developer`): `git -C "<worktree>" status --short` / `diff` + archivos nuevos. Carga tus skills; lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §4, `docs/arquitectura/adr/ADR-003-jwt-claims-cifrados-jwe.md` y la parte de TokenAuth/UserSession de `docs/api/contrato-api.md`.

Resumen del autor: Core `App/Security/UserSessions/{UserSession,UserSessionConsts,UserSessionManager}` (caché de validez 1 min, invalidada en Logout/Revoke); Application `UserSessionAppService` (GetAll, Revoke; no revoca la propia; permisos `Pages.Security.UserSessions[.ChangeStatus]`); Web.Core `JwtKeyConfigurer` (≥32 bytes), `AccessTokenFactory` (JsonWebTokenHandler, HS256 + A256KW/A256CBC-HS512), `TokenAuthController` (Authenticate crea sesión, Logout); Web.Host `AuthConfigurer` (TokenDecryptionKey, MapInboundClaims=false, OnTokenValidated rechaza revocados), Swagger Bearer + `SwaggerTagResolver`; `DbSet<UserSession>` temporal sin configuración ni migración (lo hará el DBA); localización en ambos XML; 16 tests nuevos (70/0).

Foco: seguridad del JWE (algoritmos, validación de issuer/audience/lifetime, que no se acepten JWS sin cifrar ni `alg:none`), que `AbpSession.UserId`/roles/tenant sigan resolviéndose con `MapInboundClaims=false`, SignalR con `enc_auth_token`, revocación correcta y sin consulta a BD por request más allá de la caché, logs Security sin datos sensibles, permisos y localización correctos, DDD (reglas en entidad/manager). Señala si el `DbSet` sin configuración rompe algo (p. ej. migraciones pendientes que EF detecte).

Ejecuta en el worktree: `dotnet build backend/StarterKit.Project.sln` y `dotnet test backend/test/StarterKit.Project.Tests`. No imprimas secretos. Veredicto con el formato de tu rol.
