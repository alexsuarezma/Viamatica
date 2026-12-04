# F1-04+F1-05 cifrado de campos y ejecutor de SP

- **Fecha:** 2026-12-04T19:27:49.331Z
- **Agente:** `database-engineer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tareas **F1-04 + F1-05** (Fase 1) del proyecto Viamatica. Trabajas en un **worktree aislado** (base `developer`). No hagas commit ni push: deja los cambios y reporta la ruta del worktree. Lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §3 y §4, `docs/arquitectura/adr/ADR-002-*.md` y `ADR-004-*.md`, y carga `stored-procedures`, `seguridad-y-logging`, `convenciones-proyecto`. Nunca imprimas secretos. Copia los `appsettings.Development.json` del repo principal (`E:\9.4.2 - copia\backend\src\StarterKit.Project.Web.Host\` y `...\Migrator\`) a tu worktree para ejecutar; agrega en tu copia local un `Encryption:Key` de desarrollo generado (32 bytes base64) y reporta que el usuario debe agregarlo a sus archivos locales (sin imprimir el valor; placeholders vacíos en appsettings versionados y examples).

**Referencia a adaptar:** `D:\repos\Invoicing Application\san32-invoicing\aspnet-core\src\San32Invoicing.EntityFrameworkCore\EntityFrameworkCore\Repositories\StoredProcedureRepository.cs` (y su interfaz en Core `App/Common/Repository`, constantes `AppsStoredProcedureNameConsts`, scripts `db/StoreProcedure/spr*.sql`). Léelos y adapta la estructura (no copies lo que contradiga el skill).

## F1-05 — Ejecutor de funciones/SP
- Core `App/Shared/Data/`: `IStoredProcedureExecutor` (agnóstico: `DbParam(name, value, DbType?)`), métodos async `QueryAsync<T>(fn, params)`, `ScalarAsync<T>(fn, params)`, `QueryTableAsync(fn, params)` (DataTable o lista de diccionarios), `ExecuteProcedureAsync(sp, params)` (CALL) y `ExecuteScriptAsync(sql)`; `StoredProcedureNames` (constantes, vacías por ahora salvo una de prueba si la necesitas).
- EF `***.cs`: usa la conexión y transacción de la UoW actual (`IDbContextProvider<ProjectDbContext>`, `Database.GetDbConnection()`, `Database.CurrentTransaction?.GetDbTransaction()`), abre la conexión si hace falta, comando de **texto** `SELECT * FROM fn(p_a => @p_a, …)`; **nunca** `CommandType.StoredProcedure`. Mapper case/underscore-insensitive con conversión de tipos (DateOnly, DateTime, decimal, enums, nullables). Timeout `App:CommandTimeout`. Validar nombres de función con regex `^[a-z_][a-z0-9_]*$` (anti inyección).
- `backend/db/StoreProcedure/` + `README.md` (convenciones; catálogo vacío que se llenará en F2-05) y una función trivial `00_fn_health_check()` que devuelva `now()` y versión, para probar el pipeline.
- Despliegue: `.sql` como `EmbeddedResource` (link) en el csproj EF; `***.cs` llamado desde `SeedHelper`, ejecuta en orden por nombre con `NpgsqlCommand` crudo, sólo si el proveedor es Npgsql (los tests InMemory lo saltan).
- Fake/registro para tests en `ProjectTestModule` si hace falta.

## F1-04 — Cifrado de campos (AES-256 determinístico)
- Core puerto `IFieldEncryptor` (`Encrypt/Decrypt`, idempotente con prefijo `enc:v1:`); EF/infra `DeterministicAesFieldEncryptor`: AES-256-CBC, IV = primeros 16 bytes de HMAC-SHA256(claveHmac, textoPlano), claves derivadas de `Encryption:Key` con HKDF (una para AES, otra para HMAC). Falla al arrancar si la clave falta o no tiene 32 bytes (mensaje claro sin el valor).
- `EncryptedStringConverter : ValueConverter<string,string>` (null-safe; si el valor ya tiene el prefijo no re-cifra).
- Aplicar en `ProjectDbContext.OnModelCreating` a: `User.EmailAddress`, `User.NormalizedEmailAddress`, `UserAccount.EmailAddress`, `UserLoginAttempt.UserNameOrEmailAddress` (ojo: también lleva nombres de usuario; cifrar todo el campo está bien). Longitud de esas columnas → 512. `User.Identification` aún no existe (llega en F2-01): deja preparado el helper `builder.IsEncrypted()` para usarlo después.
- Las búsquedas por correo que hace ABP (`FindByEmailAsync`, login por correo) comparan `NormalizedEmailAddress == valor`: verifica que con el converter EF traduce la constante cifrada y el login por correo sigue funcionando.
- Migración EF (`EncryptSensitiveColumns`) que amplía las columnas.
- `SensitiveDataEncryptionMigrator` en el seed: re-cifra las filas existentes cuyo valor no empiece con `enc:v1:` (SQL directo por lotes, idempotente).
- `AuditLogs`: ABP guarda parámetros de AppServices; anota en el reporte que los DTO sensibles necesitan `[DisableAuditing]` (tarea BE) y verifica el estado actual.
- Tests unitarios del cifrador (determinismo, round-trip, prefijo, null, clave inválida).

## Verificación
- `dotnet build` + `dotnet test` verdes.
- Migrator dos veces en tu worktree contra PostgreSQL local (misma BD de desarrollo; es aceptable porque el cambio es parte del plan aprobado): verifica con `psql`/consulta de sólo lectura que `Users.EmailAddress` y `NormalizedEmailAddress` empiezan por `enc:v1:` (muestra sólo los primeros 10 caracteres), que `SELECT * FROM fn_health_check()` responde y que el login de `administrador01` por **correo** y por usuario siguen funcionando (arranca Web.Host del worktree en `http://localhost:5203`).
- ⚠ Advierte en el reporte: tras correr tu Migrator, la BD local queda cifrada y el Web.Host del usuario (sin `Encryption:Key` hasta que integremos) leerá correos cifrados; por eso el usuario debe agregar la clave a su configuración al integrar.

Reporte con el formato de tu rol.
