# F1-08 base del design system, interceptores y loading

- **Fecha:** 2026-12-04T19:28:24.950Z
- **Agente:** `frontend-developer`
- **Aislamiento:** worktree
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Tarea **F1-08** (Fase 1) del proyecto Viamatica. Trabajas en un **worktree aislado** (base `developer`). No hagas commit ni push: deja los cambios y reporta la ruta del worktree. Lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §6, `docs/arquitectura/adr/ADR-007-*.md`, y carga `design-system`, `convenciones-proyecto`, `claude-design`. Ejecuta `npm ci` en `frontend/` de tu worktree antes de compilar.

## Qué hacer
1. **Interceptores** (`frontend/src/shared/interceptors/`), registrados una sola vez en `root.module.ts` (ya usa `provideHttpClient(withInterceptorsFromDi())` y `AbpHttpInterceptor`):
   - `ApiHeadersInterceptor`: `X-Correlation-Id` (uuid por request), `X-Client-App: viamatica-web`, `Accept-Language: es-EC`.
   - `LoadingInterceptor` + `LoadingService` (signal con contador de requests en vuelo; ignora requests marcadas con un `HttpContextToken` `SKIP_LOADING`, p. ej. heartbeats y SignalR).
   - `AuthErrorInterceptor`: 401 → limpiar token y redirigir a `/account/login` (con returnUrl), 403 → mensaje localizado; no duplicar los mensajes de error que ya muestra `AbpHttpInterceptor`.
2. **`ServiceProxyModule`**: hoy se importa en módulos lazy y reinstancia los proxies; los proxies NSwag son `@Injectable()` y se proveen en ese módulo. Haz que se provean una sola vez (importarlo sólo en root o convertirlo a `providedIn`-equivalente sin editar `service-proxies.ts`, que es generado). Verifica que nada se rompe.
3. **Design system base** (`frontend/src/shared/design-system/`, prefijo `vm-`, standalone, OnPush, signals, archivos .ts/.html/.scss separados, `index.ts` de exportaciones):
   - tokens `src/assets/sass/design-system/_tokens.scss` (paleta: primario #1F5FD1, activo #174BA8, light #E6EEFB, sidebar #0F1623, acento #5EEAD4, fondo #F4F6F9; radios, espaciados, sombras) como variables SASS **y** CSS custom properties `--vm-*`; mueve las clases de `src/assets/sass/layout/_forms.scss` a `design-system/_forms.scss` (mantén los nombres de clase para no romper los diálogos existentes).
   - `vm-loading-bar` (en el shell `app.component.html` y en `account`), directiva `vmBusy`.
   - `vm-data-grid` (columnas configurables, `vmCell` templates, acciones por fila, orden y paginación en servidor emitiendo eventos, estados vacío/carga/error), `vm-pagination` (reemplaza `abp-pagination-controls`; migra los usos existentes en usuarios y roles), `vm-page-toolbar`.
   - `vm-form-field` (label, required, hint, primer error localizado del control), `vm-input`, `vm-select`, `vm-date`, `vm-switch` (ControlValueAccessor; `markForCheck` en `writeValue`).
   - `vm-status-badge`, `vm-stat-card`, `vm-empty-state`.
   - `vm-modal-header`/`vm-modal-footer` (reemplazan `abp-modal-header/footer` actuales manteniendo sus inputs `subtitle`, `icon`, `iconColor`, `avatarText`, `showRequiredNote`; migra los diálogos de usuarios y roles) y `vm-password-requirements` (mueve `shared/components/password-requirements`).
   - `VmConfirmService` (sweetalert2, Promise<boolean>), `VmNotifyService` (wrapper de `abp.notify`).
   - `VmValidators` en `shared/design-system/validators/`: `userName`, `password` (reutiliza `shared/helpers/user-validation.ts`, que pasa a ser la fuente), `identification` (`^\d{10,13}$`), `mobilePhone` (`^09\d{8}$`), `minAge(16)`, `notEqualTo`, `matchField`.
   - `vm-file-upload`, `vm-import-result` y `vm-chart` **no** en esta tarea (llegan en F5).
   - Una página interna `/app/design-system` (sólo en desarrollo o protegida por un permiso de Admin existente) que muestre los componentes con sus estados — útil para el chequeo de fidelidad.
   - Textos con `l('Clave')`; lista en tu reporte las claves nuevas que el backend debe agregar en ambos XML (no edites XML).
4. `docs/design/design-system.md`: catálogo con API y ejemplo de uso de cada componente; actualiza la tabla del skill si cambiaste alguna API (el skill está en `.claude/skills/design-system/SKILL.md`; puedes editarlo para reflejar la API real).
5. Specs zoneless (`***()`) para: validadores, `vm-form-field` (muestra error), `vm-data-grid` (estado vacío y emite pageChange), `LoadingService`/`LoadingInterceptor`, `ApiHeadersInterceptor`.

## Verificación
`npm run lint` (0 errores), `npm run test:ci`, `npm run build` en tu worktree. Los diálogos de usuarios y roles y el login deben verse igual que antes (compara el HTML/clases; si puedes, arranca `npx ng serve --port 4300` contra el API del usuario en https://localhost:44311 y revisa visualmente; si no, repórtalo).

Reporte con el formato de tu rol (incluye claves de localización faltantes y componentes creados).
