# Gate G0 revisión de código de la Fase 0

- **Fecha:** 2026-12-04T18:39:58.773Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Revisión del **gate G0 (Fase 0 — Fundaciones)** del proyecto Viamatica, repo `E:\9.4.2 - copia` (rama `developer`, todo sin commitear: revisa con `git -C "E:\9.4.2 - copia" status --short` y `git -C "E:\9.4.2 - copia" diff` + los archivos nuevos sin seguimiento). Carga tus skills (`convenciones-proyecto`, `ddd-backend`, `design-system`, `seguridad-y-logging`) y lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` (secciones 0, 1, 4 y la Fase 0 de la sección 7) y `AI/TABLERO.md`.

**Nunca imprimas valores de secretos** en tu veredicto (cadenas de conexión, contraseñas, claves): si encuentras uno, cita archivo:línea y el nombre de la clave.

## Alcance (lo que cambió en esta fase)
- **F0-05 (devops):** secretos fuera de `appsettings*.json` versionados → `appsettings.Development.json` (ignorado) + `appsettings.Development.example.json` + `.env.example`; `PassPhraseConfigurer` (Core/Configuration) aplicado en `PreInitialize` de Web.Host y Migrator; `AppConfigurations.GetEnvironmentNameOrDefault`; `ProjectDbContextFactory` lee el appsettings del entorno; `ProjectTestModule` con passphrase de prueba; `docs/operacion/configuracion.md`.
- **F0-06 (backend):** sin `LangVersion 7.2`; borrados `test/StarterKit.Project.Web.Tests`, `backend/build`, `backend/docker/ng`, `rename.ps1`, `Core/App/Cash`, `DebugHelper.cs`; `AccountAppService.Register` + DTOs eliminados; `UserAppService` sin `EmailAddress.Contains` y con `LocalizationSourceName`; tests `UserValidationRules_Tests`, `UserAppService_Tests`.
- **F0-07 (frontend):** `provideHttpClient(withInterceptorsFromDi())` único en `root.module.ts`; `HttpClientModule` fuera de módulos lazy y `ServiceProxyModule`; `AppRouteGuard.selectBestRoute`; `/app/update-password` con `change-password.module.ts`; registro eliminado; ESLint (`.eslintrc.json`), `.npmrc` `legacy-peer-deps`, `karma.conf.js` ChromeHeadlessCI, `user-validation.spec.ts` zoneless; borrados e2e/protractor/tslint/yarn.lock/web.config/csproj/sln; `.dockerignore` y `Dockerfile` del front.
- **F0-08 (DB):** `StaticUserNames` (Core), `User.DefaultPassword` eliminado, `AdminPasswordProvider` + `TenantRoleAndUserBuilder` (renombra `admin`→`administrador01` idempotente), `HostRoleAndUserCreator` (ya no crea admin host; desactiva el existente), `DefaultSettingsCreator` (complejidad de contraseña), `ProjectTestBase`, `AdminSeed_Tests`; Migrator csproj copia `appsettings.*.json`.
- **TL:** `CLAUDE.md`, `.gitignore`, `.claude/settings.json` (hooks + `includeCoAuthoredBy:false`), `.claude/agents/*`, `.claude/skills/*`, `AI/scripts/*.mjs` (hooks de registro de prompts), `AI/*.md`.

## Qué verificar especialmente
1. **Secretos:** ¿queda algún secreto real en archivos que se versionarían (incluye `appsettings.Staging.json`, `launchSettings.json`, `.env.example`, docs, `AI/`, `.claude/`)? ¿`.gitignore` cubre `appsettings.Development.json` en todas las rutas y no ignora por error archivos que sí deben versionarse (`.claude/agents`, `.claude/skills`, `.claude/settings.json`, `*.example.json`, `.env.example`)? Usa `git -C … check-ignore -v` para confirmarlo.
2. **Passphrase/admin:** fallos claros cuando falta configuración fuera de Development; que no se loguee el valor; que el seed sea idempotente y no cambie la contraseña de un `administrador01` existente; que el admin host desactivado no rompa el login del tenant Default.
3. **Frontend:** que el `AbpHttpInterceptor` quede registrado una sola vez y que el guard no genere bucles; que no se haya editado a mano `service-proxies.ts`; zoneless en el spec.
4. **Hooks de `AI/scripts`:** nunca bloquean (exit 0), `UserPromptSubmit` no escribe en stdout, la redacción de secretos es razonable.
5. Convenciones de CLAUDE.md y que los skills/agents no contradigan CLAUDE.md ni el plan.

## Verificación que puedes ejecutar
- `dotnet test "E:\9.4.2 - copia\backend\test\StarterKit.Project.Tests"` (el usuario tiene IIS Express bloqueando `Web.Host/bin`: no compiles Web.Host a su carpeta; si necesitas, usa `-o` a `C:\Users\fsuarez\AppData\Local\Temp\claude\s\824942194379\scratchpad\cr-build`).
- `cd "E:\9.4.2 - copia\frontend" && npm run lint && npm run build`.

Devuelve tu veredicto con el formato de tu definición de rol (APROBADO / CAMBIOS REQUERIDOS, bloqueantes y no bloqueantes con archivo:línea, verificación ejecutada).
