# F1-03b migración UserSessions

- **Fecha:** 2026-12-04T20:08:58.258Z
- **Agente:** `database-engineer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F1-03b** (modo ahorro: directo, reporte breve con la plantilla). Worktree aislado; confirma que tu HEAD incluye `2476592` (rama `feat/F1-transversales`); si no, `git merge feat/F1-transversales`. Sin commit. Copia los `appsettings.Development.json` de `E:\9.4.2 - copia\.claude\worktrees\agent-a5c2228e92c51c739\backend\src\StarterKit.Project.Web.Host\` y `...\Migrator\` (claves de la BD local cifrada; no imprimir ni agregar). Si C: está lleno usa `TEMP`/`TMP` en `E:\tmp`.

Crea `***.cs` para la entidad `UserSession` (Core `App/Security/UserSessions`) y regístrala; quita el TODO del `DbSet` en `ProjectDbContext`. Tabla `UserSessions`: `Id` uuid PK; `UserId` bigint NOT NULL; `TenantId` int NULL; `Jti` varchar(`UserSessionConsts.MaxJtiLength`) NOT NULL; `LoginTime`, `ExpirationTime` timestamp NOT NULL; `LogoutTime`, `RevokedTime` NULL; `RevokedByUserId` bigint NULL; `ClientIp`, `UserAgent` con las longitudes de `UserSessionConsts`. Índices: único `Jti`; parcial `(UserId) WHERE "LogoutTime" IS NULL AND "RevokedTime" IS NULL` (sesiones activas). FKs `UserId` y `RevokedByUserId` → tabla de usuarios, `DeleteBehavior.Restrict`. Migración `AddUserSessions` (revisa el .cs generado: sólo esta tabla).

Verifica: build + test; Migrator x2 contra la BD local; Web.Host del worktree en `http://localhost:5207`: login `administrador01` por usuario → 200 con token de 5 partes, `GET /api/services/app/UserSession/GetAll` con ese token → 200, `POST /api/TokenAuth/Logout` → 200, el mismo GetAll → 401. Detén tu proceso por PID.
