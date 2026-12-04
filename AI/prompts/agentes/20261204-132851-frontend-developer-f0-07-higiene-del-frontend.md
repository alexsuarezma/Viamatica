# F0-07 higiene del frontend

- **Fecha:** 2026-12-04T18:28:51.693Z
- **Agente:** `frontend-developer`
- **Modelo (override):** sonnet
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Eres el agente **frontend-developer** del equipo del proyecto Viamatica (repo en `E:\9.4.2 - copia`). Antes de nada lee y sigue tu definición de rol: `E:\9.4.2 - copia\.claude\agents\frontend-developer.md`. Lee también `E:\9.4.2 - copia\CLAUDE.md` y los skills (con Read, no con la herramienta Skill): `E:\9.4.2 - copia\.claude\skills\convenciones-proyecto\SKILL.md` y `...\design-system\SKILL.md`.

Contexto: SPA Angular 18.1 **zoneless** (`***`, sin zone.js) en `E:\9.4.2 - copia\frontend`, plantilla ABP (NgModules) + Metronic 8 demo27 + Bootstrap 5 + ngx-bootstrap. Login y backoffice ya fueron rediseñados: no rompas su apariencia.

## Tarea F0-07 — higiene del frontend (sin pantallas nuevas)

1. **Interceptor HTTP único.** Hoy el `AbpHttpInterceptor` queda registrado más de una vez porque módulos lazy (y/o `ServiceProxyModule`) importan `HttpClientModule`. Deja `HttpClient` provisto **una sola vez** en el root (`provideHttpClient(withInterceptorsFromDi())` en `root.module.ts` o equivalente) junto con el `AbpHttpInterceptor`, y quita `HttpClientModule` de los módulos lazy y de `ServiceProxyModule`. Verifica (por código) que cada request pasa una sola vez por el interceptor.
2. **Guard.** `AppRouteGuard.selectBestRoute` devuelve `/app/admin/users`, que no existe. Corrígelo para que devuelva una ruta válida (p. ej. `/app/home`, o la primera ruta permitida existente) y que un usuario sin permiso no quede en bucle.
3. **Ruta `/app/update-password`** hoy muestra la lista de usuarios. Haz que cargue el componente correcto de cambio de contraseña (`app/users/change-password/…`) — si es standalone usa `loadComponent`; si no, enrútalo al componente correcto siguiendo el estilo del archivo vecino.
4. **Quitar el auto-registro del front:** ruta `/account/register`, su componente y cualquier enlace "Registrarse" (el backend lo desactiva en otra tarea; no regeneres ni edites `service-proxies.ts`, que es generado por NSwag — si queda un método `register` sin uso en el proxy, déjalo).
5. **ESLint en lugar de TSLint:** elimina TSLint (`tslint.json`, dependencias `tslint`/`codelyzer`, configuración `lint` en `angular.json`) y configura `@angular-eslint` 18 (`eslint.config.js` flat config o `.eslintrc.json`, lo que soporte la versión 18) con `npm run lint`. Reglas razonables (recomendadas de angular-eslint + typescript-eslint); si el código existente genera muchos errores en reglas de estilo, bájalas a warning en lugar de reescribir medio proyecto, pero `npm run lint` debe terminar con código 0.
6. **Pruebas:** `ng test` hoy está roto. Deja `npm run test:ci` funcionando (Karma + ChromeHeadless `--watch=false`, o el runner que ya esté configurado) **sin zone.js**: los TestBed deben usar `***()`. Agrega al menos un spec que pase (p. ej. para `shared/helpers/user-validation.ts`: patrón de contraseña y de usuario válidos/ inválidos, `generatePassword()` cumple el patrón). Si Chrome no está disponible en la máquina, documenta el bloqueo en el reporte pero deja la configuración correcta.
7. **Limpieza de archivos ajenos:** borra `frontend/*.csproj`, `frontend/*.sln`, `frontend/web.config` (o en `src/`), `yarn.lock`, y protractor/e2e (`e2e/`, `protractor.conf.js`, dependencias `protractor` y su target en `angular.json`). Estandariza en **npm** (`package-lock.json`); scripts de package.json sin yarn.
8. **`.dockerignore` del frontend** (`frontend/.dockerignore`): que excluya `node_modules`, `dist`, `.angular`, `coverage`, `.git`.

## Verificación obligatoria
Desde `E:\9.4.2 - copia\frontend`: `npm install` (si cambiaste dependencias), `npm run lint`, `npm run test:ci`, `npm run build`. Las tres deben terminar OK (reporta salida resumida). No arranques `npm start` en primer plano.

## Restricciones
- Sólo tocas `E:\9.4.2 - copia\frontend\`. Nada de backend, docs, `.claude/` ni `AI/`.
- Nunca edites a mano `frontend/src/shared/service-proxies/service-proxies.ts`.
- Sin `template:`/`styles:` inline en componentes nuevos.
- Nada de git commit/push.

## Reporte final (obligatorio, como tu último mensaje)
```
## Resultado F0-07 — Estado: DONE | PARTIAL | BLOCKED
Archivos tocados / borrados: …
Dependencias agregadas / quitadas: …
Verificación: npm run lint → … · npm run test:ci → … · npm run build → …
Pendientes / riesgos: …
```
