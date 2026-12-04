import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { LoadingService } from '@shared/interceptors/loading.service';
import { VmLocalizer } from '../core/vm-localizer';

/** Barra de progreso superior: visible mientras `LoadingService` tenga requests en vuelo. */
@Component({
  selector: 'vm-loading-bar',
  standalone: true,
  templateUrl: './vm-loading-bar.component.html',
  styleUrl: './vm-loading-bar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmLoadingBarComponent {
  readonly loading = inject(LoadingService);
  readonly i18n = inject(VmLocalizer);
}
