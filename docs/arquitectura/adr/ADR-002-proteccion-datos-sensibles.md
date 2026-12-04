# ADR-002 — Contraseña con hash PBKDF2; correo e identificación con AES-256 determinístico

- **Estado:** Aceptado (plan aprobado, 2026-12-04). La extensión al socio (S-39) está pendiente de confirmar (P-02).
- **Requisitos:** REQ-B07, REQ-R08, REQ-R12, REQ-E03

## Contexto

El enunciado exige: "La contraseña, identificación y correo de los usuarios deben estar protegidos (cifrados) en la base de datos". A la vez, el sistema necesita:

- hacer login por nombre de usuario **o correo**;
- impedir correos e identificaciones duplicados;
- buscar socios por identificación ("si un socio ya se registró, se debe buscar por identificación");
- devolver el correo y la identificación en claro en las pantallas de mantenimiento.

## Decisión

1. **Contraseña: hash, no cifrado.** Se usa el `PasswordHasher` de ASP.NET Identity que trae ABP (PBKDF2 con sal por usuario e iteraciones). Nunca se guarda ni se puede recuperar en claro. Se considera que el hash cumple "protegidos (cifrados)" y lo explica el README. Los cambios pasan por `UserValidationRules` y las `PasswordOptions` de Identity (mínimo 10).
2. **Correo e identificación: AES-256 determinístico.**
   - `DeterministicAesFieldEncryptor` (puerto `IFieldEncryptor`):
     - AES-256-CBC;
     - IV = primeros 16 bytes de `HMAC-SHA256(clave_mac, texto_plano)`;
     - salida `enc:v1:` + Base64(IV ‖ cifrado).
   - El mismo texto plano siempre produce el mismo cifrado. Por eso funcionan la **igualdad**, los **índices únicos** y el login por correo normalizado.
   - `EncryptedStringConverter` (EF `ValueConverter`) cifra al escribir y descifra al leer. El dominio y los DTOs ven el valor claro.
   - Columnas `varchar(1100)` (el formato SIV autenticado con prefijo `enc:v1:` ocupa más que el texto plano; F1-04).
   - Se aplica a `Users.EmailAddress`, `Users.NormalizedEmailAddress`, `Users.Identification`, `UserAccounts.EmailAddress` y `UserLoginAttempts.UserNameOrEmailAddress`. Si se confirma S-39, también a `Members.Identification` y `Members.Email`.
   - Para el VO `Identification` se compone un solo converter: VO ↔ string cifrado.
3. **Clave.**
   - `Encryption__Key` (32 bytes, Base64), sólo por variable de entorno. Debe ser la misma en el Migrator y la API.
   - De ella se derivan la clave AES y la clave MAC (HKDF o dos claves explícitas).
   - El prefijo `enc:v1:` permite rotar a `v2` más adelante.
4. **Migración de datos existentes.** `SensitiveDataEncryptionMigrator` (seed) cifra los valores que todavía no empiezan con `enc:v1:`. Es idempotente.
5. **Higiene.**
   - `[DisableAuditing]` en `Password`, `EmailAddress`, `Identification` y `ResetCode` de los DTO, para que no lleguen a `AuditLogs`.
   - `[SensitiveData]` + política de destructuring de Serilog para enmascarar.
   - Nunca se loguean estos valores en claro.

## Consecuencias

- **+** Cumple el enunciado sin perder login por correo, unicidad ni búsqueda por identificación.
- **+** Un volcado de la BD no expone correos ni identificaciones legibles.
- **−** Sólo se puede buscar por **igualdad**: nada de `Contains`, `LIKE`, `StartsWith` ni orden alfabético sobre esas columnas. Hay que quitar `EmailAddress.Contains` del filtro de usuarios de la plantilla. Los filtros de texto buscan por nombre y apellido.
- **−** El cifrado determinístico revela cuándo dos filas tienen el mismo valor (análisis de frecuencia). Se acepta porque esa igualdad es justamente lo que se necesita para la unicidad.
- **−** **Perder `Encryption__Key` es perder los datos.** Hay que respaldarla fuera del repositorio. Rotarla exige una migración de re-cifrado.
- **−** Las columnas crecen a 1100 y no se pueden usar índices de rango.

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| Cifrado reversible de la contraseña | Mala práctica (OWASP): quien tenga la clave lee todas las contraseñas, y nadie necesita leerlas. |
| AES con IV aleatorio (no determinístico) | Más fuerte, pero impide la igualdad: no hay unicidad, ni login por correo, ni búsqueda por identificación. |
| IV aleatorio + "blind index" (columna HMAC aparte para buscar) | La mejor opción en seguridad, pero duplica columnas y complica los converters de ABP (`NormalizedEmailAddress`). Queda como evolución (`enc:v2`). |
| `pgcrypto` en PostgreSQL | La clave tendría que viajar en las consultas o vivir en la BD, y el cifrado se acopla al motor. |
| TDE / cifrado de disco | No protege ante quien tiene acceso SQL. No cumple "protegidos en la base de datos" a nivel de dato. |
