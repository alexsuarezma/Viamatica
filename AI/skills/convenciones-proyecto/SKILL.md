---
name: convenciones-proyecto
description: Checklists operativos de las convenciones de CLAUDE.md para el proyecto Viamatica (ABP + Angular). Úsalo siempre que vayas a crear o modificar código en backend/ o frontend/ — una entidad, un AppService, un DTO, un permiso, una pantalla, una ruta, un componente — para seguir la receta paso a paso y no olvidar piezas (migración, matriz de permisos, menú, localización en ambos XML, proxies, tests).
---

# Convenciones del proyecto — recetas

`CLAUDE.md` es la fuente de verdad; este skill la convierte en pasos verificables.

## Receta backend: recurso nuevo `{Modulo}/{Recurso}`

1. **Dominio** (`Core/App/{Modulo}/{Recurso}/`)
   - [ ] `{Recurso}.cs`: `FullAuditedEntity<TKey>`, setters privados, ctor protegido para EF, factory `Create(...)` que valida, métodos de comportamiento.
   - [ ] Constantes de longitud en `{Recurso}Consts.cs` (`MaxNameLength = 120`).
   - [ ] Reglas que necesitan repositorios u otros agregados → `{Recurso}Manager : DomainService`.
   - [ ] Errores de negocio: `throw new UserFriendlyException(L("Clave"))` (en managers vía `LocalizationSource`).
2. **Datos** (database-engineer)
   - [ ] `DbSet<{Recurso}>` en `ProjectDbContext`.
   - [ ] `Configurations/{Modulo}/{Recurso}Configuration.cs` (`IEntityTypeConfiguration`): tabla, longitudes, índices (únicos con `HasFilter("\"IsDeleted\" = false")` cuando aplique), checks, FKs, `decimal(10,2)`.
   - [ ] Migración EF con nombre descriptivo; revisar el `.cs` generado.
   - [ ] Seed si es catálogo (idempotente).
3. **Permisos y menú**
   - [ ] `PermissionNames.Pages_{Modulo}_{Recurso}` (+ `_Create`, `_Edit`, `_Delete`…).
   - [ ] Nodo en `ProjectAuthorizationProvider` con `L("Permission:...")`.
   - [ ] Fila en `RolePermissionMatrix` (¿qué roles?).
   - [ ] Ítem en `MenuCreator` (ruta, ícono `ki-outline`, permiso, orden, padre).
4. **Aplicación** (`Application/App/{Modulo}/{Recurso}/`)
   - [ ] `I{Recurso}AppService : IApplicationService`.
   - [ ] `{Recurso}AppService : ProjectAppServiceBase` con `[AbpAuthorize(PermissionNames.X)]` en clase y en métodos de escritura.
   - [ ] `Dto/`: `{Recurso}Dto : EntityDto<int?>`, `CreateOrEdit{Recurso}Dto`, `Get{Recurso}sInput : PagedAndSortedResultRequestDto` (+ `Filter`).
   - [ ] `MapProfile/{Recurso}MapProfile : Profile` (sólo entidad → DTO).
   - [ ] Métodos: `GetAll`, `GetForEdit`, `CreateOrEdit`, `Delete` (+ acciones de negocio).
   - [ ] El AppService **orquesta**: obtiene, llama a la entidad/manager, guarda. Nada de `if` de reglas de negocio aquí.
5. **Localización**: claves en `Project.xml` **y** `Project-es-EC.xml`, en el bloque `<!-- {Modulo} -->`.
6. **Tests**: `backend/test/StarterKit.Project.Tests/App/{Modulo}/{Recurso}AppService_Tests.cs` (válidos, inválidos, por rol).
7. **Postman**: carpeta del recurso en la colección (qa-engineer).
8. **Contrato**: actualizar `docs/api/contrato-api.md`.

## Receta frontend: pantalla nueva

1. [ ] Diseño aprobado + handoff (`docs/design/pantallas/…`).
2. [ ] Proxies regenerados por el dueño de proxies (nunca editar `service-proxies.ts`).
3. [ ] `src/app/modules/{modulo}/{modulo}.routes.ts` con `canMatch/canActivate: [permissionGuard]` y `data: { permission: 'Pages.…' }`; registrado con `loadChildren` en `app-routing.module.ts`.
4. [ ] Carpeta por componente: `x.component.ts` + `.html` (+ `.scss` si hay estilos propios). `standalone: true`, `changeDetection: OnPush`, extiende `AppComponentBase`.
5. [ ] Estado con `signal()`/`computed()`; `subscribe` → `.set()`; callbacks de ngx-bootstrap/sweetalert → signals o `cd.markForCheck()`.
6. [ ] UI desde el design system (`vm-data-grid`, `vm-form-field`, `vm-status-badge`…). Patrón repetido → promover al DS primero.
7. [ ] Mensajes: `this.notify.success(this.l('SavedSuccessfully'))`, confirmaciones con `VmConfirmService`, loading con `vmBusy`/`LoadingService`.
8. [ ] Acciones protegidas con `isGranted('Pages.…')` en el template.
9. [ ] `npm run lint && npm run build` (+ `test:ci`).

## Lista de "nunca"

- Nunca `DateTime.Now`/`Clock.Now` para "hoy" de negocio → `IBusinessClock.Today`.
- Nunca reglas de negocio en controllers, AppServices o perfiles AutoMapper.
- Nunca editar migraciones aplicadas ni `service-proxies.ts`.
- Nunca `CommandType.StoredProcedure` (Npgsql 8 → `CALL`).
- Nunca buscar con `Contains`/`LIKE` en columnas cifradas (correo, identificación).
- Nunca loguear contraseñas, tokens, correo o identificación en claro.
- Nunca secretos en `appsettings*.json` versionados.
- Nunca `template:`/`styles:` inline ni clases AdminLTE/BS4.
- Nunca claves de localización sólo en un XML.
- Nunca reintroducir multi-tenancy, selector de idioma o el auto-registro.
- Nunca commitear sin pedido del usuario; nunca `Co-Authored-By: Claude` (skill `commits-git`).
