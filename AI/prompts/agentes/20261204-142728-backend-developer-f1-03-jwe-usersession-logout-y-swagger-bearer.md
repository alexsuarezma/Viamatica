# F1-03 JWE, UserSession, Logout y Swagger bearer

- **Fecha:** 2026-12-04T19:27:28.113Z
- **Agente:** `backend-developer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F1-03** (Fase 1) del proyecto Viamatica. Trabajas en un **worktree aislado** (base `developer`). No hagas commit ni push: deja los cambios y reporta la ruta del worktree. Lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §4, `docs/arquitectura/adr/ADR-003-jwt-claims-cifrados-jwe.md`, `docs/api/contrato-api.md` (TokenAuth, UserSession) y carga `convenciones-proyecto`, `seguridad-y-logging`, `ddd-backend`. Nunca imprimas secretos. Copia los `appsettings.Development.json` del repo principal (`E:\9.4.2 - copia\backend\src\StarterKit.Project.Web.Host\` y `...\Migrator\`) a tu worktree para ejecutar (ignorados; no los agregues). Agrega a tu copia local una `Authentication:JwtBearer:EncryptionKey` de desarrollo generada (32 bytes base64) y reporta que el usuario debe agregarla a su `appsettings.Development.json` (no imprimas el valor; el placeholder vacío va en los appsettings versionados y en el example).

## Qué hacer
1. **JWE:** `TokenAuthController` emite con `JsonWebTokenHandler` + `SecurityTokenDescriptor`: firma HS256 con `SecurityKey` y `EncryptingCredentials(new SymmetricSecurityKey(encKey), SecurityAlgorithms.Aes256KW, SecurityAlgorithms.Aes256CbcHmacSha512)` con `EncryptionKey`. Token de 5 partes. Claims mínimos (sub/userId, name, role, tenant si aplica, `jti`, los que ABP necesita para la sesión: revisa `AbpClaimTypes`/`ClaimTypes.NameIdentifier`). Expiración desde `Authentication:JwtBearer:ExpirationMinutes` (default 60), reflejada en `ExpireInSeconds`.
2. **Validación:** `AuthConfigurer` con `TokenDecryptionKey`, `MapInboundClaims = false` (ajusta para que `AbpSession.UserId` siga funcionando; revisa `NameClaimType`/`RoleClaimType` y el mapeo que ABP espera). Usa `JsonWebTokenHandler` en las opciones (`UseSecurityTokenValidators=false` en .NET 8). Mantén SignalR con `enc_auth_token` (el query string trae el token cifrado con `SimpleStringCipher` → JWE). Valida al arrancar que `SecurityKey` y `EncryptionKey` tengan ≥ 32 bytes, con mensaje claro sin el valor (como `PassPhraseConfigurer`).
3. **`UserSession`** (entidad de dominio en `***.cs`): Id Guid, UserId, TenantId, Jti, CreationTime/LoginTime, ExpirationTime, LastActivityTime?, LogoutTime?, RevokedTime?, ClientIp, UserAgent (cortos); factory `Start(...)`, métodos `Logout(now)`, `Revoke(now, byUserId)`, `IsActive(now)`. Manager `UserSessionManager` (Core): `StartAsync`, `EndAsync(jti)`, `IsRevokedAsync(jti)` con caché corta (ABP ICacheManager, 1 min) para no consultar BD en cada request. **No crees configuración EF ni migración** (es del database-engineer): sólo agrega en tu reporte la especificación (tabla `UserSessions`, índices único `Jti` y `(UserId, LogoutTime)`), y para que compile y los tests pasen agrega temporalmente el `DbSet<UserSession>` en `ProjectDbContext` — nada más en EF. Los tests InMemory funcionan sin migración.
4. `Authenticate` crea la `UserSession`. Nuevo `POST api/TokenAuth/Logout` (autenticado): cierra la sesión del jti actual, revoca y registra en log `Security`. `OnTokenValidated` rechaza jti revocados o sesiones cerradas (401) y registra Warning Security.
5. `UserSessionAppService` (Application/App/Security/UserSessions): `GetAll` (paginado, filtro por usuario/activas; permiso `Pages.Security.UserSessions` — agrega la constante y el nodo de permiso si no existen, y anótalo para la matriz F2-01) y `Revoke(EntityDto<Guid>)`.
6. **Swagger:** esquema bearer (`AddSecurityDefinition` + `AddSecurityRequirement`), tags por módulo (agrupar por el segmento `App/{Modulo}` del namespace o por nombre de servicio).
7. Localización: claves nuevas en **ambos** XML.

## Verificación
- `dotnet build` y `dotnet test` verdes; tests de `UserSessionManager` (inicio, logout, revocado) y de que `Authenticate` devuelve un token de 5 partes.
- Arranca Web.Host en el worktree (`Kestrel__Endpoints__Http__Url=http://localhost:5202`): login `administrador01` (contraseña en appsettings.Development.json, no la imprimas) → token con 5 partes → `GET /***` con el token devuelve el usuario → `Logout` → la misma llamada devuelve 401. Reporta los códigos.
- Revisa que el frontend sigue pudiendo autenticarse sin cambios (el token es opaco para el front; si el front decodifica el JWT en algún sitio, repórtalo — no edites `frontend/`).

Reporte con el formato de tu rol + especificación para el database-engineer.
