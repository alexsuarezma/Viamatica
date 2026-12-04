/** Valores de `WelcomeSummaryDto.scope` (backend `WelcomeScopes`). */
export const WELCOME_SCOPES = {
  all: 'ALL',
  supervisor: 'SUPERVISOR',
  advisor: 'ADVISOR',
  none: 'NONE'
} as const;

/** Fila de las tablas del Supervisor (pendientes y rechazos). */
export interface WelcomeUserRow {
  id: number;
  user: string;
  fullName: string;
  roleName: string;
  statusId: string;
  statusLabel: string;
  date: string;
  rejectionReason: string;
}
