# Planes y beneficios — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-Plans · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI24 CA1, REQ-R14, REQ-B23 · Ruta: `/app/memberships/plans` · Permiso: `Pages.Memberships.Plans` (+ `.Create`, `.Edit`, `.Delete`); beneficios: `Pages.Memberships.Benefits` (se gestionan dentro del plan)

## Layout
Shell Admin → tarjeta con toolbar (búsqueda, estado, "Nuevo plan") → grid → paginación. Modal grande (660 px) con datos del plan, switch de activo y lista editable de beneficios.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Grid | `vm-data-grid` | columnas: plan (nombre + descripción), duración, precio (derecha), beneficios (chips, "+n"), estado (`vm-status-badge`), acciones editar/eliminar |
| Formulario | `vm-modal-*`, `vm-form-field`, `vm-input`, `vm-switch` | |
| Beneficios | lista dinámica de `vm-input` + botón quitar + "Agregar beneficio" | FormArray; los quitados se eliminan lógicamente en el servidor |
| Confirmación | `VmConfirmService` | eliminar plan |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| name | texto | 1–100, único | `FieldRequired`, `PlanNameAlreadyExists` |
| description | texto | ≤ 150, contador | — |
| durationMonths | entero | 1–36 | `PlanDataInvalid` |
| price | decimal | > 0, 2 decimales | `PlanDataInvalid` |
| isActive | switch | por defecto activo | — |
| benefits[].name | texto | 1–50 | `BenefitNameRequired` |

## Estados
vacío: "Aún no hay planes" + CTA · carga: skeleton · error: reintentar · validación: mensajes bajo cada campo (duración, precio, beneficio vacío) · éxito: toast "Plan X guardado con N beneficios" · negocio: `PlanNameAlreadyExists`, `PlanHasCurrentMemberships` (sugerir inactivarlo).

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `Plans.NewPlan` / `EditPlan` | Nuevo plan / Editar plan | New plan / Edit plan |
| `Plans.Duration` | Duración (meses) | Duration (months) |
| `Plans.DurationValue` | {0} mes(es) | {0} month(s) |
| `Plans.Price` | Precio (USD) | Price (USD) |
| `Plans.Benefits` | Beneficios incluidos | Included benefits |
| `Plans.AddBenefit` | Agregar beneficio | Add benefit |
| `Plans.NoBenefits` | Sin beneficios | No benefits |
| `Plans.ActiveHint` | Un plan inactivo no se ofrece en inscripciones ni cambios de plan. | Inactive plans are not offered. |
| `BenefitNameRequired` | Escribe el beneficio o quítalo (máx. 50 caracteres). | Enter the benefit or remove it (max 50). |
| `Plans.Saved` | Plan {0} guardado con {1} beneficios | Plan {0} saved with {1} benefits |
| `Plans.ConfirmDelete` | ¿Eliminar "{0}"? También se eliminan sus beneficios. | Delete "{0}"? Its benefits are also deleted. |
| `Plans.Empty` | Aún no hay planes | No plans yet |

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Listar | `Plan.GetAll` | `GetPlansInput` → `PagedResultDto<PlanDto>` |
| Editar | `Plan.GetForEdit` / `CreateOrEdit` | `CreateOrEditPlanDto` (con `benefits[]`) |
| Eliminar | `Plan.Delete` | `EntityDto<int>` |

## Variantes por rol
Sólo Admin. El Asesor consulta planes en Atención vía `Plan.GetLookup`.
