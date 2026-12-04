import { Injectable, inject } from '@angular/core';
import { BsModalService } from 'ngx-bootstrap/modal';
import { Observable, of } from 'rxjs';
import { VmReasonDialogComponent, VmReasonDialogOptions } from './vm-reason-dialog.component';

/** Abre `vm-reason-dialog`. Emite el motivo (recortado) o `null` si el usuario cancela. */
@Injectable({ providedIn: 'root' })
export class VmReasonDialogService {
  private readonly modal = inject(BsModalService);

  open(options: VmReasonDialogOptions): Observable<string | null> {
    const ref = this.modal.show(VmReasonDialogComponent, { class: 'modal-dialog-centered', initialState: { options } });
    return ref.content?.result.asObservable() ?? of(null);
  }
}
