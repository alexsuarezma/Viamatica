# ADR-003 — JWT con claims cifrados (JWE) y sesiones revocables

- **Estado:** Aceptado (plan aprobado, 2026-12-04)
- **Requisitos:** REQ-N05 (obligatorio), REQ-B25, REQ-B08, REQ-UI09

## Contexto

El enunciado pide "Implementar JWT con claims encriptadas (Obligatorio)". La plantilla emite un JWT firmado (JWS, 3 partes) con `JwtSecurityTokenHandler`: los claims se leen en jwt.io.

Además, el dashboard pide indicadores de "sesión activa o inactiva". También hace falta un logout real: invalidar el token antes de que expire, por ejemplo al inactivar o bloquear un usuario. Un JWT puro es *stateless* y no ofrece ninguna de las dos cosas.

## Decisión

1. **Emisión (JWE anidado).**
   - `TokenAuthController` usa `JsonWebTokenHandler.CreateToken(SecurityTokenDescriptor)` con:
     - `SigningCredentials`: HS256 con `Authentication:JwtBearer:SecurityKey`;
     - `EncryptingCredentials`: `SecurityAlgorithms.Aes256KW` (`A256KW`) + `SecurityAlgorithms.Aes256CbcHmacSha512` (`A256CBC-HS512`), con `Authentication:JwtBearer:EncryptionKey` (256 bits).
   - Resultado: JWE compacto de **5 partes**. Los claims (userId, nombre, rol, tenant, `jti`, `iat`) viajan cifrados.
   - Claims mínimos, para no inflar el token (cookie `Abp.AuthToken` y query de SignalR).
   - Expiración desde `Authentication:JwtBearer:ExpirationMinutes`.
2. **Validación.** `AuthConfigurer` configura `TokenValidationParameters` con:
   - `IssuerSigningKey` + `TokenDecryptionKey`;
   - `ValidateIssuer/Audience/Lifetime`, `ClockSkew = 0`;
   - `MapInboundClaims = false` (conserva los nombres de claims que ABP espera);
   - `UseSecurityTokenValidators = false` (usa `JsonWebTokenHandler`).
3. **Sesiones (`UserSession`).**
   - `Authenticate` crea una fila `UserSession` (PK `Guid`) con `Jti`, `LoginTime`, `ExpirationTime`, IP y user agent.
   - `JwtBearerEvents.OnTokenValidated` rechaza el token (401) si su `jti` está revocado o tiene logout. Usa una caché corta en memoria para no consultar la BD en cada request.
   - Eventos que revocan:
     - `TokenAuth/Logout`, que además cierra la `DeskSession` del usuario;
     - `UserSession/Revoke` (Admin);
     - cambio del usuario a `INA`/`BLO`/`REC` o su eliminación (S-12);
     - restablecimiento de contraseña.
   - Los rechazos se registran como Warning de categoría `Security`.
4. **SignalR.** Se mantiene el mecanismo de ABP: `enc_auth_token` = JWE cifrado con `SimpleStringCipher` (`App:PassPhrase` por variable de entorno). `QueryStringTokenResolver` lo descifra antes de validar.
5. **Secretos.** `SecurityKey` y `EncryptionKey` sólo por variables de entorno (`Authentication__JwtBearer__*`). Los appsettings versionados quedan vacíos.
6. **Swagger.** Esquema `Bearer` para pegar el token en "Authorize".

## Consecuencias

- **+** Cumple el requisito obligatorio de forma verificable: 5 partes, `alg/enc` en el header, ilegible en jwt.io.
- **+** Logout real, revocación inmediata e indicador "con sesión activa" (S-52).
- **−** La API ya no es 100 % *stateless*: cada request valida el `jti` (mitigado con caché). Con varias réplicas, la caché debería ser distribuida; con una sola réplica en Docker alcanza.
- **−** El front no puede leer los claims del token. Usa `Session/GetCurrentLoginInformations` y `AbpUserConfiguration`, como ya hace ABP.
- **−** Rotar `EncryptionKey` invalida todos los tokens vigentes (aceptable: obliga a volver a iniciar sesión).

## Alternativas consideradas

| Alternativa | Por qué no |
|---|---|
| JWS firmado + cifrar cada claim por separado con `SimpleStringCipher` | No es un estándar. Los nombres de claims y la estructura quedan visibles. Es frágil con ABP. |
| Tokens opacos con *introspection* / referencia en BD | Pierde el "JWT" que pide el enunciado. |
| JWE "directo" (`dir` + A256GCM) | Válido, pero A256KW + A256CBC-HS512 es la combinación que `Microsoft.IdentityModel` soporta de forma más estable para claves simétricas y es la que fija el plan. |
| Sin `UserSession` (sólo expiración corta) | No hay logout real ni indicador de sesión activa (REQ-UI09). |
