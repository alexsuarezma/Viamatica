# F1-04+F1-05 cifrado y ejecutor de SP

- **Fecha:** 2026-12-04T19:40:15.018Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Revisa las tareas **F1-04 (cifrado AES-256 determinístico de columnas) + F1-05 (ejecutor de funciones/SP adaptado de san32)** del proyecto Viamatica. Cambios **sin commitear** en el worktree `E:\9.4.2 - copia\.claude\worktrees\agent-a5c2228e92c51c739` (rama `worktree-agent-a5c2228e92c51c739`, base `developer`): `git -C "<worktree>" status --short` / `diff` + archivos nuevos. Carga tus skills (incluye `stored-procedures`); lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §3-§4, `docs/arquitectura/adr/ADR-002-*.md` y `ADR-004-*.md`. Referencia original: `D:\repos\Invoicing Application\san32-invoicing\aspnet-core\src\San32Invoicing.EntityFrameworkCore\EntityFrameworkCore\Repositories\StoredProcedureRepository.cs`.

Resumen del autor: Core `App/Shared/Data/{IStoredProcedureExecutor,DbParam,StoredProcedureNames}`, `App/Shared/Security/IFieldEncryptor` (+consts); EF `Encryption/{DeterministicAesFieldEncryptor (AES-256-CBC, IV=HMAC, HKDF), EncryptedStringConverter (+IsEncrypted()), FieldEncryptionProvider (acceso estático perezoso)}`, `Repositories/{StoredProcedureExecutor, SqlRowMapper, StoredProcedureOptions}`, `***`, `***` (re-cifra por lotes y repara `NormalizedEmailAddress`); migración `20261204193342_EncryptSensitiveColumns` (columnas a 512); `db/StoreProcedure/00_fn_health_check.sql` + README; hosts pasan `Encryption:Key` y `App:CommandTimeout`; 73/73 tests.

Foco: corrección criptográfica (determinismo deliberado y sus límites, HKDF, manejo de clave inválida, no filtrar la clave), que el login por correo y `FindByEmail` de ABP funcionen (comparación por igualdad con el valor normalizado cifrado), idempotencia del migrador de datos y que no dañe datos (transacciones, lotes), el `FieldEncryptionProvider` estático (riesgos en tests paralelos o con varias instancias), el ejecutor: une conexión/transacción de la UoW, nunca `CommandType.StoredProcedure`, validación anti-inyección de nombres, mapeo de tipos, timeout; despliegue embebido con `NpgsqlCommand` y sólo Npgsql; la migración (sólo AlterColumn, Down simétrico). Indica qué DTOs necesitan `[DisableAuditing]` (el autor detectó `AuthenticateModel.UserNameOrEmailAddress`, `UserDto/CreateUserDto.EmailAddress`).

Ejecuta en el worktree: `dotnet build backend/StarterKit.Project.sln` y `dotnet test backend/test/StarterKit.Project.Tests`. No imprimas secretos (hay claves en los `appsettings.Development.json` del worktree: no las leas en voz alta). Veredicto con el formato de tu rol.
