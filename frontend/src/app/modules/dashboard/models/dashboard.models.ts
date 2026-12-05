import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { VM_BUSINESS_TIME_ZONE } from '@shared/design-system';

/** Máximo de días entre Desde y Hasta; replica `DateRangeInput.MaxDays` (S-53). */
export const DASHBOARD_MAX_RANGE_DAYS = 366;

export interface DashboardRange {
  /** `yyyy-MM-dd` */
  from: string;
  /** `yyyy-MM-dd` */
  to: string;
}

export type DashboardPreset = 'today' | 'last7' | 'last30' | 'thisMonth';

export const DASHBOARD_PRESETS: { id: DashboardPreset; label: string }[] = [
  { id: 'today', label: 'Dashboard.Today' },
  { id: 'last7', label: 'Dashboard.Last7Days' },
  { id: 'last30', label: 'Dashboard.Last30Days' },
  { id: 'thisMonth', label: 'Dashboard.ThisMonth' }
];

/** Fila de la tabla de puntos (valores ya formateados para mostrar). */
export interface DeskIndicatorRow {
  deskId: number;
  deskName: string;
  isActive: boolean;
  assignedAdvisors: number;
  ticketsIssued: number;
  ticketsAttended: number;
  ticketsInProgress: number;
  ticketsAnnulled: number;
  ticketsPending: number;
  avgWait: string;
  avgAttention: string;
}

export interface AttentionTypeTotalRow {
  id: string;
  name: string;
  count: number;
}

export interface AdvisorIndicatorRow {
  userId: number;
  fullName: string;
  userName: string;
  statusId: string;
  statusLabel: string;
  deskName: string;
  hasActiveSession: boolean;
  attentionsCompleted: number;
  attentionsAnnulled: number;
  avgAttention: string;
}

export interface SupervisorIndicatorRow {
  userId: number;
  fullName: string;
  userName: string;
  statusId: string;
  statusLabel: string;
  hasActiveSession: boolean;
  ticketsIssued: number;
  usersCreated: number;
  usersPending: number;
}

/** Fecha de hoy en la zona de negocio (America/Guayaquil) como `yyyy-MM-dd`. */
export function businessToday(): string {
  // en-CA formatea como yyyy-MM-dd
  return new Intl.DateTimeFormat('en-CA', { timeZone: VM_BUSINESS_TIME_ZONE }).format(new Date());
}

function dayNumber(value: string): number {
  const [y, m, d] = value.split('-').map(Number);
  return Math.round(Date.UTC(y, m - 1, d) / 86_400_000);
}

function addDays(value: string, days: number): string {
  return new Date((dayNumber(value) + days) * 86_400_000).toISOString().slice(0, 10);
}

export function presetRange(preset: DashboardPreset, today: string): DashboardRange {
  switch (preset) {
    case 'last7':
      return { from: addDays(today, -6), to: today };
    case 'last30':
      return { from: addDays(today, -29), to: today };
    case 'thisMonth':
      return { from: `${today.slice(0, 8)}01`, to: today };
    default:
      return { from: today, to: today };
  }
}

/** Mismo criterio que el backend: Desde ≤ Hasta y Hasta − Desde ≤ 366 días. */
export function isValidRange(from: string | null | undefined, to: string | null | undefined): boolean {
  if (!from || !to) {
    return true;
  }
  const diff = dayNumber(to) - dayNumber(from);
  return diff >= 0 && diff <= DASHBOARD_MAX_RANGE_DAYS;
}

/**
 * Validador para Desde y Hasta: lee ambos campos del grupo padre y devuelve `{ dateRange: mensaje }`;
 * `vm-form-field` muestra el texto tal cual, así el error aparece en los dos campos.
 */
export function dateRangeValidator(fromName: string, toName: string, message: () => string): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const parent = control.parent;
    if (!parent) {
      return null;
    }
    const from = parent.get(fromName)?.value as string | null;
    const to = parent.get(toName)?.value as string | null;
    return isValidRange(from, to) ? null : { dateRange: message() };
  };
}

/** Minutos promedio → `12.5 min`; sin dato → `—`. */
export function formatMinutes(value: number | null | undefined): string {
  return value === null || value === undefined ? '—' : `${Number(value).toFixed(1)} min`;
}
