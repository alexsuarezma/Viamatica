# F1-08 design system e interceptores

- **Fecha:** 2026-12-04T19:40:54.023Z
- **Agente:** `code-reviewer`
- **Sesión:** 8a34ca87-949c-4897-ae07-4e8310ec9a6f

## Prompt

Revisa la tarea **F1-08** (base del design system `vm-*`, interceptores HTTP, `LoadingService`, migración de paginación/modales) del proyecto Viamatica. Cambios **sin commitear** en el worktree `E:\9.4.2 - copia\.claude\worktrees\agent-a1757b9e8cfa5aad6` (rama `worktree-agent-a1757b9e8cfa5aad6`, base `developer`): `git -C "<worktree>" status --short` / `diff` + archivos nuevos. Carga tus skills (sobre todo `design-system` y `convenciones-proyecto`); lee `CLAUDE.md`, `AI/PLAN-DESARROLLO.md` §6 y `docs/arquitectura/adr/ADR-007-*.md`.

Resumen del autor: `shared/interceptors/` (ApiHeaders → Loading → AuthError → AbpHttpInterceptor; `SKIP_LOADING`; 401 limpia token y redirige con returnUrl; 403 mensaje si no lo dio Abp); `shared/design-system/` con vm-data-grid, vm-pagination, vm-page-toolbar, vm-form-field, vm-input, vm-select, vm-date, vm-switch, vm-status-badge, vm-stat-card, vm-empty-state, vm-loading-bar, vmBusy, vm-modal-header/footer, vm-password-requirements, VmConfirmService, VmNotifyService, VmLocalizer, VmValueAccessor, VmValidators, página `/app/design-system` (permiso `Pages.Roles`); tokens SCSS `_tokens.scss`/`_components.scss`/`_forms.scss`; `ServiceProxyModule` sólo en RootModule; diálogos de usuarios/roles migrados a `vm-*`; eliminados `shared/components/{modal,pagination,password-requirements}`; skill `design-system` actualizado; lint 0 errores, test:ci 33/33, build OK.

Foco: reglas zoneless (OnPush, signals, `markForCheck` en CVA y callbacks de terceros), componentes standalone con archivos separados (nunca `template:`/`styles:` inline), accesibilidad, que los validadores repliquen exactamente las reglas del backend (`UserValidationRules`, identificación `^\d{10,13}$`, celular `^09\d{8}$`), interceptores (orden, no duplicar mensajes de Abp, bucles de redirección en 401, manejo de `/TokenAuth/Authenticate`), que no se haya editado `service-proxies.ts`, que los proxies sigan inyectándose en los módulos lazy, regresiones visuales probables en usuarios/roles (paginador reimplementado), coherencia del skill con la API real.

Ejecuta en `frontend/` del worktree (ya tiene `node_modules`): `npm run lint`, `npm run test:ci`, `npm run build`. Veredicto con el formato de tu rol.
