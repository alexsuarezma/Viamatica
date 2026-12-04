import { ChangeDetectionStrategy, Component, Injector, inject, output, signal } from '@angular/core';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { AppComponentBase } from '@shared/app-component-base';
import { VmModalFooterComponent, VmModalHeaderComponent, VmOptionCardComponent } from '@shared/design-system';
import { StringLookupDto } from '@shared/service-proxies/service-proxies';
import { ATTENTION_TYPE_ICONS } from '../../tickets/models/ticket-models';

/** Elegir el tipo del proceso adicional del mismo turno y socio. `initialState: { types, ticketCode }`. */
@Component({
  selector: 'app-add-process-dialog',
  standalone: true,
  imports: [VmModalHeaderComponent, VmModalFooterComponent, VmOptionCardComponent],
  templateUrl: './add-process-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AddProcessDialogComponent extends AppComponentBase {
  readonly modalRef = inject(BsModalRef);

  /** Los asigna `initialState`. */
  types: StringLookupDto[] = [];
  ticketCode = '';

  readonly icons = ATTENTION_TYPE_ICONS;
  readonly selected = signal<string | null>(null);
  readonly chosen = output<string>();

  constructor(injector: Injector) {
    super(injector);
  }

  confirm(): void {
    const type = this.selected();
    if (!type) {
      return;
    }
    this.chosen.emit(type);
    this.modalRef.hide();
  }
}
