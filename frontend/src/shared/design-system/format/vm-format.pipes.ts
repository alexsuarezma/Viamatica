import { Pipe, PipeTransform } from '@angular/core';

/** Zona de negocio (ADR / `IBusinessClock`): los instantes UTC se muestran en hora de Guayaquil. */
export const VM_BUSINESS_TIME_ZONE = 'America/Guayaquil';

type Instant = { toDate(): Date } | Date | string | null | undefined;

function toDate(value: Instant): Date | null {
  if (!value) {
    return null;
  }
  if (value instanceof Date) {
    return value;
  }
  if (typeof value === 'string') {
    const d = new Date(value);
    return isNaN(d.getTime()) ? null : d;
  }
  return value.toDate();
}

/** Formatea un instante (moment, Date o ISO) en hora de Guayaquil. `mode`: `datetime` (por defecto), `time`, `date`. */
export function vmFormatInstant(value: Instant, mode: 'datetime' | 'time' | 'date' = 'datetime'): string {
  const date = toDate(value);
  if (!date) {
    return '';
  }
  const options: Intl.DateTimeFormatOptions = { timeZone: VM_BUSINESS_TIME_ZONE };
  if (mode !== 'time') {
    Object.assign(options, { day: '2-digit', month: '2-digit', year: 'numeric' });
  }
  if (mode !== 'date') {
    Object.assign(options, { hour: '2-digit', minute: '2-digit', hour12: false });
  }
  return new Intl.DateTimeFormat('es-EC', options).format(date);
}

/** Fecha de negocio `yyyy-MM-dd` → `dd/MM/yyyy` (sin conversión de zona). */
export function vmFormatBusinessDate(value: string | null | undefined): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value ?? '');
  return match ? `${match[3]}/${match[2]}/${match[1]}` : '';
}

/** Monto en USD con 2 decimales (`$ 35.00`). */
export function vmFormatMoney(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : `$ ${Number(value).toFixed(2)}`;
}

/** `{{ ticket.issuedTime | vmInstant: 'time' }}` */
@Pipe({ name: 'vmInstant', standalone: true })
export class VmInstantPipe implements PipeTransform {
  transform(value: Instant, mode: 'datetime' | 'time' | 'date' = 'datetime'): string {
    return vmFormatInstant(value, mode);
  }
}

/** `{{ member.birthDate | vmBusinessDate }}` */
@Pipe({ name: 'vmBusinessDate', standalone: true })
export class VmBusinessDatePipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    return vmFormatBusinessDate(value);
  }
}

/** `{{ plan.price | vmMoney }}` */
@Pipe({ name: 'vmMoney', standalone: true })
export class VmMoneyPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return vmFormatMoney(value);
  }
}
