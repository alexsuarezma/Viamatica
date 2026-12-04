import { ChangeDetectionStrategy, Component, Injector, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AppComponentBase } from '@shared/app-component-base';
import { VmCatalogConfig, VmCatalogPageComponent } from '@shared/design-system';
import { CatalogKind, buildCatalogConfig } from '../models/catalog-definitions';

/** Pantalla de un catálogo (REQ-UI24 CA2): elige la configuración por `data.catalog` de la ruta. */
@Component({
  selector: 'app-catalog-screen',
  standalone: true,
  imports: [VmCatalogPageComponent],
  templateUrl: './catalog-screen.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class CatalogScreenComponent extends AppComponentBase {
  readonly config: VmCatalogConfig;

  constructor(injector: Injector) {
    super(injector);
    const kind = inject(ActivatedRoute).snapshot.data['catalog'] as CatalogKind;
    this.config = buildCatalogConfig(kind, injector);
  }
}
