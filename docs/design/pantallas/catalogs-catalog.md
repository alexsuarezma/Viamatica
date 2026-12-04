# Catálogos (patrón común) — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Catalogs · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI24 CA2, REQ-B23, REQ-R09 CA3, S-50 · Rutas: `/app/catalogs/{user-statuses | attention-types | attention-statuses | membership-statuses | payment-methods}` · Permisos: `Pages.Security.UserStatuses`, `Pages.Attention.AttentionTypes`, `Pages.Attention.AttentionStatuses`, `Pages.Memberships.MembershipStatuses`, `Pages.Memberships.PaymentMethods` (+ `.Create/.Edit/.Delete`)

## Layout
Un solo componente parametrizado, **`vm-catalog-page` en el design system** (decisión del usuario, 2026-12-04): toolbar (búsqueda, estado, "Nuevo …") → `vm-data-grid` → modal pequeño (420 px). Entradas: título, permiso, tipo de clave (`text3` | `auto-int`), servicio.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Grid | `vm-data-grid` | columnas: código/id, descripción, origen (Sistema con candado / Personalizado), estado; Estados de atención agrega `code` |
| Formulario | `vm-modal-*`, `vm-form-field`, `vm-input`, `vm-switch` | código en mayúsculas, `maxlength=3`; bloqueado si el registro es de sistema o se edita |
| Eliminar | botón de ícono | deshabilitado con `aria-label` explicativo si `isSystem` |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| id/código | texto (3 letras) | `^[A-Z]{3}$`, único, sólo alta | `CatalogCodeInvalid` |
| description | texto | obligatorio, ≤ 100 | `FieldRequired` |
| isActive | switch | por defecto activo | — |

Formas de pago: sin campo código (id numérico autogenerado).

## Estados
vacío/carga/error del grid estándar · validación de código bajo el campo · éxito: toast "{0} creado correctamente" · `SystemCatalogItemCannotBeDeleted` como alerta/toast.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Catalog.Code` / `Id` / `Description` | Código / Id / Descripción | Code / Id / Description |
| `Catalog.Origin` | Origen | Origin |
| `Catalog.System` / `Custom` | Sistema / Personalizado | System / Custom |
| `Catalog.CodeHint` | Las reglas del sistema dependen de este código; sólo puedes editar la descripción. | System rules depend on this code; only the description is editable. |
| `CatalogCodeInvalid` | Debe tener 3 letras mayúsculas (A–Z). | Must be 3 uppercase letters. |
| `Catalog.ActiveHint` | Los inactivos no aparecen en las listas de selección. | Inactive items are hidden from lists. |
| `Catalog.Created` | {0} creado correctamente | {0} created |
| `Catalog.NewAttentionType` | Nuevo tipo | New type |
| `Menu.UserStatuses` etc. | ver semilla de menú (modelo-dominio §7.6) | |

(`SystemCatalogItemCannotBeDeleted` ya existe.)

## Endpoints
`{UserStatus|AttentionType|AttentionStatus|MembershipStatus|PaymentMethod}.GetAll / GetForEdit / CreateOrEdit / Delete` con `GetCatalogInput`, `CatalogDto<TKey>`, `CreateOrEditCatalogDto<TKey>`.

## Variantes por rol
Sólo Admin; `GetLookup` queda abierto a autenticados para los selects de otras pantallas.
