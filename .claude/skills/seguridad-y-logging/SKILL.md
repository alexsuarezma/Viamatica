---
name: seguridad-y-logging
description: Reglas de seguridad y logging del backend de Viamatica — hash vs cifrado de datos sensibles, columnas cifradas, JWE, secretos por variables de entorno, Serilog (categorías Audit/Security, niveles, qué nunca se loguea) y correlation id. Úsalo siempre que toques autenticación, tokens, contraseñas, correo o identificación, configuración/secretos, appsettings, logs, auditoría o manejo de errores.
---

# Seguridad y logging

## Datos sensibles

| Dato | Tratamiento | Búsqueda |
|---|---|---|
| Contraseña | **Hash** PBKDF2 (Identity de ABP). Irreversible. Nunca cifrado reversible. | — |
| Correo (`EmailAddress`, `NormalizedEmailAddress`) | **AES-256 determinístico** (`EncryptedStringConverter`, prefijo `enc:v1:`) | sólo igualdad (`==` sobre el valor normalizado) |
| Identificación (usuario y socio) | AES-256 determinístico | sólo igualdad |
| Tokens, códigos de reset | No se persisten en claro más de lo necesario; nunca se loguean | — |

- Columnas cifradas: `varchar(1100)`. Prohibido `Contains`/`StartsWith`/`LIKE`/orden alfabético sobre ellas.
- La clave (`Encryption__Key`, 32 bytes base64) es la misma en Migrator y API. **Perderla = perder los datos.**
- DTOs: `[DisableAuditing]` en `Password`, `EmailAddress`, `Identification`, `ResetCode`; ABP no los guarda en `AuditLogs`.
- Logs: propiedades marcadas `[SensitiveData]` se enmascaran por la política de destructuring de Serilog.

## Secretos

- Sólo por variables de entorno (`__` como separador): `ConnectionStrings__Default`, `Authentication__JwtBearer__SecurityKey`, `Authentication__JwtBearer__EncryptionKey`, `Encryption__Key`, `App__PassPhrase`, `App__AdminPassword`, `Smtp__Host/Port/UserName/Password`.
- `appsettings*.json` versionados: valores vacíos o placeholders. Desarrollo local: `appsettings.Development.json` (ignorado) copiado de `appsettings.Development.example.json`, o `.env`.
- Nunca imprimir secretos en respuestas, logs, excepciones, Postman o READMEs.

## JWT con claims cifrados (JWE)

- `TokenAuthController` emite con `JsonWebTokenHandler`: firma HS256 (`SecurityKey`) + cifrado `A256KW` / `A256CBC-HS512` (`EncryptionKey`). Resultado: token de **5 partes**, ilegible en jwt.io.
- `AuthConfigurer`: `TokenDecryptionKey`, `MapInboundClaims = false`, `OnTokenValidated` rechaza `jti` revocados (`UserSession`).
- Claims mínimos (userId, nombre, rol, tenant, jti) para no inflar la cookie.
- Expiración desde `Authentication:JwtBearer:ExpirationMinutes`.

## Autorización

- Todo AppService con `[AbpAuthorize]`; anónimos sólo los explícitos (login, recuperación de contraseña) con `[AbpAllowAnonymous]`.
- Los permisos por rol salen de `RolePermissionMatrix`; el Admin **no** tiene Atención ni Socios.
- Filtrado por propietario cuando aplica (el Supervisor sólo ve los usuarios que creó).

## Serilog

- Configuración en la sección `Serilog` de appsettings (niveles por namespace, sinks). Sinks: consola, `App_Data/Logs/app-.log` (rolling diario) y `App_Data/Logs/audit-.json` (formato compacto, sólo categoría Audit).
- Plantillas estructuradas, **nunca** interpolación:
  ```csharp
  Logger.Info($"Usuario {user.UserName} creado");          // ✗
  _log.Information("Usuario {UserId} creado por {ActorId}", user.Id, AbpSession.UserId); // ✓
  ```
- Enriquecedores: `CorrelationId` (cabecera `X-Correlation-Id`, la genera `CorrelationIdMiddleware` si falta), `UserId`, `TenantId`, `ClientIp`.

| Evento | Nivel | Categoría | Quién lo escribe |
|---|---|---|---|
| Create/Update/Delete de entidades | Information | Audit | `EntityChangeLoggingInterceptor` (automático; no duplicar en AppServices) |
| Login OK / fallido | Information / Warning | Security | `LogInManager.SaveLoginAttemptAsync` |
| Logout, token revocado | Information / Warning | Security | `TokenAuthController`, `OnTokenValidated` |
| Bloqueo por intentos, rechazo de usuario, conflicto de sesión de punto | Warning | Security | managers |
| `UserFriendlyException` | Warning | — | filtro de excepciones |
| Excepción no controlada | Error | — | ABP / middleware |

## Nunca se loguea

Contraseñas (ni hash), tokens/JWE, códigos de reset, `Encryption__Key`, correo o identificación en claro, cadenas de conexión, cuerpos completos de request de login.

## Checklist de revisión

- [ ] Ningún secreto en archivos versionados
- [ ] `[DisableAuditing]` / `[SensitiveData]` en propiedades sensibles nuevas
- [ ] Logs estructurados sin datos sensibles
- [ ] Endpoints nuevos con `[AbpAuthorize]` correcto
- [ ] Búsquedas sobre columnas cifradas sólo por igualdad
