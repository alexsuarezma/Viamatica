# Configuración y secretos

Los `appsettings*.json` versionados **no contienen credenciales**: los secretos llegan por variables de entorno (`Seccion__Clave`) o, en desarrollo local, por `appsettings.Development.json` (ignorado por git). Orden de precedencia: `appsettings.json` < `appsettings.{Entorno}.json` < variables de entorno.

## Preparar el entorno local

1. Copiar `backend/src/StarterKit.Project.Web.Host/appsettings.Development.example.json` a `appsettings.Development.json` (misma carpeta) y completar los valores.
2. Copiar `backend/src/StarterKit.Project.Migrator/appsettings.Development.example.json` a `appsettings.Development.json` (misma carpeta). Debe usar la **misma** cadena de conexión y el **mismo** `App:PassPhrase` que el Web.Host.
3. Web.Host corre con `ASPNETCORE_ENVIRONMENT=Development` (launchSettings). El Migrator usa `ASPNETCORE_ENVIRONMENT`/`DOTNET_ENVIRONMENT` y, si no hay ninguno, `Development`.
4. Para Docker: copiar `.env.example` a `.env` y completarlo.

## Variables

| Variable | Obligatoria | Para qué sirve |
|---|---|---|
| `ConnectionStrings__Default` | Sí (API, Migrator) | Conexión a PostgreSQL |
| `Authentication__JwtBearer__SecurityKey` | Sí (API) | Firma HS256 del JWT |
| `Authentication__JwtBearer__EncryptionKey` | Sí (API, con JWE) | Cifrado de claims del JWT (32 bytes base64) |
| `Encryption__Key` | Sí (API, Migrator, con cifrado de campos) | AES-256 de correo e identificación; igual en ambos, perderla = perder datos |
| `App__PassPhrase` | Sí (API, Migrator) | Frase de paso de ABP (settings cifrados). Si falta, el proceso no arranca |
| `App__AdminPassword` | Sí (seed, sólo al crear o renombrar el admin) | Contraseña inicial de `administrador01`. Debe cumplir la regla de contraseña (10–30, mayúscula, minúscula, dígito y especial). Si `administrador01` ya existe no se usa ni se cambia. Si el seed necesita crear/renombrar el admin y falta o es inválida, el Migrator/API falla con un mensaje claro |
| `App__SeedDemoData` | No | `true` siembra datos demo (`supervisor01`, `asesor0001`, `asesor0002`, 3 puntos con un asesor en el 1 y otro en el 2, 3 planes con beneficios, 5 socios). Cualquier otro valor o ausente = sin demo. Idempotente |
| `App__DemoUserPassword` | No (sólo con demo) | Contraseña de los 3 usuarios demo; misma regla que `App__AdminPassword`. Si falta, la demo se crea sin usuarios (advertencia en el log); si es inválida, el seed falla con un mensaje claro. Nunca en código |
| `App__ServerRootAddress` | No | URL pública de la API |
| `App__ClientRootAddress` | No | URL del front (enlaces de correo) |
| `App__CorsOrigins` | No | Orígenes CORS separados por coma |
| `Smtp__Host/Port/UserName/Password/EnableSsl/DefaultFromAddress` | Para correo | Envío de recuperación de contraseña |
| `POSTGRES_USER/PASSWORD/DB` | Sólo compose | Inicialización del contenedor PostgreSQL |

Las variables marcadas con funciones aún no implementadas (JWE, cifrado de campos, SMTP) se consumirán cuando lleguen sus tareas (F1-03, F1-04, F2-04, F1-06).

## Reglas

- Nunca commitear `.env` ni `appsettings.Development.json`; no imprimir secretos en logs ni respuestas.
- Los valores `"<definir por variable de entorno>"` de los appsettings versionados son placeholders.
- Las credenciales que estuvieron en el commit `0af74fa` están comprometidas y deben **rotarse**.

## Usuario administrador

- Usuario sembrado: `administrador01` (tenant Default). Reemplaza al `admin/123qwe` de la plantilla: si existía, el seed lo renombra conservando Id y roles; el `admin` host queda desactivado.
- La contraseña de desarrollo está en `appsettings.Development.json` (Web.Host y Migrator, ignorados por git), clave `App:AdminPassword`.
- El Migrator copia `appsettings.*.json` a su carpeta de salida, así `dotnet run` en `backend/src/StarterKit.Project.Migrator` toma la configuración de Development sin variables de entorno.
