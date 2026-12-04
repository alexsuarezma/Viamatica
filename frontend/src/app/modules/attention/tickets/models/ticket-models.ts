/** Estado derivado del turno que devuelve la API (S-29). */
export type TicketBoardStatus = 'PENDING' | 'IN_PROGRESS' | 'FINISHED' | 'ANNULLED';

export interface TicketStatusInfo {
  /** Código para `vm-status-badge` (define el color). */
  badge: string;
  /** Clave de localización. */
  label: string;
  icon: string;
  tone: 'warning' | 'primary' | 'success' | 'secondary';
}

export const TICKET_STATUSES: Record<TicketBoardStatus, TicketStatusInfo> = {
  PENDING: { badge: 'PEN', label: 'Tickets.Pending', icon: 'ki-time', tone: 'warning' },
  IN_PROGRESS: { badge: 'ATE', label: 'Tickets.InProgress', icon: 'ki-people', tone: 'primary' },
  FINISHED: { badge: 'FIN', label: 'Tickets.Finished', icon: 'ki-check-circle', tone: 'success' },
  ANNULLED: { badge: 'ANU', label: 'Tickets.Annulled', icon: 'ki-cross-circle', tone: 'secondary' }
};

export const TICKET_STATUS_ORDER: TicketBoardStatus[] = ['PENDING', 'IN_PROGRESS', 'FINISHED', 'ANNULLED'];

/** Ícono Keenicons por tipo de atención (INS, PAG, CPL, CFP, CAN). Lo usan Turnos y Atención al socio. */
export const ATTENTION_TYPE_ICONS: Record<string, string> = {
  INS: 'ki-user-tick',
  PAG: 'ki-dollar',
  CPL: 'ki-arrows-loop',
  CFP: 'ki-credit-cart',
  CAN: 'ki-cross-circle'
};

/** Intervalo de refresco del tablero (no hay SignalR en v1). */
export const TICKET_BOARD_REFRESH_MS = 15000;
