import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import { VmLocalizer } from './vm-localizer';

/** Proveedores comunes de los specs del design system: zoneless + localizador que devuelve `clave|args`. */
export const vmTestProviders = () => [
  provideExperimentalZonelessChangeDetection(),
  { provide: VmLocalizer, useValue: { l: (key: string, ...args: unknown[]) => [key, ...args].join('|') } }
];
