import { Injectable, inject } from '@angular/core';
import { LocalizationService } from 'abp-ng2-module';
import { AppConsts } from '@shared/AppConsts';

/**
 * Localización ligera para los componentes del design system (no arrastra `AppComponentBase`,
 * por lo que es fácil de probar sustituyendo `LocalizationService`).
 */
@Injectable({ providedIn: 'root' })
export class VmLocalizer {
  private readonly localization = inject(LocalizationService);

  /** Devuelve el texto localizado (o la propia clave si no existe) con los `{0}`, `{1}`… reemplazados. */
  l(key: string, ...args: unknown[]): string {
    const text = this.localization.localize(key, AppConsts.localization.defaultLocalizationSourceName) || key;
    return args.reduce<string>((acc, value, i) => acc.split(`{${i}}`).join(String(value)), text);
  }
}
