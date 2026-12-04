# F1-04+F1-05 segunda revisión

- **Fecha:** 2026-12-04T20:01:06.144Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Segunda revisión de **F1-04 + F1-05** (cifrado determinístico de columnas, ejecutor de funciones SQL) del proyecto Viamatica. Worktree sin commitear: `E:\9.4.2 - copia\.claude\worktrees\agent-a5c2228e92c51c739` (base `developer`): `git -C "<worktree>" status --short` / `diff`. Carga tus skills; lee `CLAUDE.md`, ADR-002 y ADR-004.

Primera pasada pediste 4 bloqueantes. El autor reporta:
1. `Encrypt`/converter cifran siempre; idempotencia en `IFieldEncryptor.EncryptIfPlain` (sólo el migrador), que acepta el prefijo sólo si descifra y verifica; `RepairUserNormalizedEmails` omite filas ilegibles.
2. `Decrypt` autentica (HMAC(macKey, plain)[..16] vs IV con FixedTimeEquals → CryptographicException sin valor); `Run()` verifica la clave descifrando hasta 20 valores existentes antes de cifrar y aborta si no verifica (probado con clave aleatoria).
3. `[DisableAuditing]` en AuthenticateModel.UserNameOrEmailAddress, CreateUserDto/UserDto.EmailAddress, ChangePasswordDto.Current/NewPassword, ResetPasswordDto.AdminPassword/NewPassword; nuevo seed `AuditLogSanitizer` que vacía `AuditLogs.Parameters` de esos métodos.
4. `Security/EncryptedEmail_Tests.cs` (FindByEmail + LoginAsync por correo/mayúsculas/usuario; prefijo falso). InMemory no aplica converters al almacenar, así que verifica el valor que entrega el converter.
No bloqueantes: columnas a 1100 con migración nueva `20261204195618_WidenEncryptedColumns` (Down documentado), comentario de no-transacción, `ExecuteScriptAsync` eliminado, `FieldEncryptionProvider.Configure` falla con otra clave (huella), `SqlRowMapper` con nombre de columna en errores.

Verifica que estén realmente resueltos y sin regresiones. Atención: ¿el esquema SIV (IV = HMAC truncado a 128 bits) da integridad suficiente? ¿`AuditLogSanitizer` es seguro (sólo actualiza esas filas, idempotente, sin borrar otras columnas)? ¿La migración 1100 es coherente con las longitudes del modelo (`HasMaxLength`) y el snapshot? ¿El test 4 realmente probaría una regresión del converter? Ejecuta `dotnet build backend/StarterKit.Project.sln` y `dotnet test backend/test/StarterKit.Project.Tests` en el worktree. NO leas ni imprimas los `appsettings.Development.json`. Veredicto con el formato de tu rol.
