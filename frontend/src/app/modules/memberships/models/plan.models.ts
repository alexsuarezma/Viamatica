/** Límites del agregado `Plan` / `Benefit` (espejo de `Plan.cs` y `Benefit.cs` del backend). */
export const PLAN_LIMITS = {
  nameMaxLength: 100,
  descriptionMaxLength: 150,
  minDurationMonths: 1,
  maxDurationMonths: 36,
  benefitNameMaxLength: 50
} as const;

/** Precio > 0 con hasta 2 decimales. */
export const PLAN_PRICE_PATTERN = /^\d+(\.\d{1,2})?$/;

/** Beneficios visibles como chips en el grid antes de "+n". */
export const PLAN_VISIBLE_BENEFITS = 3;

/** Datos que recibe el modal por `initialState` de ngx-bootstrap. */
export interface PlanEditModalState {
  planId?: number;
}
