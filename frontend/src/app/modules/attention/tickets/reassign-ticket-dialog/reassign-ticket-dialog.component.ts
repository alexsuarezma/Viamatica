import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import {
  VmFormFieldComponent,
  VmModalFooterComponent,
  VmModalHeaderComponent,
  VmOption,
  VmSelectComponent,
  VmTicketCodeComponent
} from '@shared/design-system';
import { ReassignTicketInput, TicketDto, TicketServiceProxy } from '@shared/service-proxies/service-proxies';

/** Reasignar un turno pendiente a otro punto (conserva su código). `initialState: { ticket, desks }`. */
@Component({
  selector: 'app-reassign-ticket-dialog',
  standalone: true,
  imports: [ReactiveFormsModule, VmModalHeaderComponent, VmModalFooterComponent, VmFormFieldComponent, VmSelectComponent, VmTicketCodeComponent],
  templateUrl: './reassign-ticket-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ReassignTicketDialogComponent extends AppComponentBase implements OnInit {
  readonly modalRef = inject(BsModalRef);
  private readonly tickets = inject(TicketServiceProxy);

  /** Los asigna `initialState`. */
  ticket!: TicketDto;
  desks: VmOption<number>[] = [];

  readonly options = signal<VmOption<number>[]>([]);
  readonly saving = signal(false);
  readonly deskId = new FormControl<number | null>(null, Validators.required);
  readonly form = new FormGroup({ deskId: this.deskId });

  readonly saved = output<TicketDto>();

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.options.set(this.desks.filter((d) => d.value !== this.ticket.deskId));
  }

  save(): void {
    this.deskId.markAsTouched();
    if (this.form.invalid) {
      return;
    }
    this.saving.set(true);
    this.tickets
      .reassign(new ReassignTicketInput({ ticketId: this.ticket.id, deskId: this.deskId.value! }))
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe((ticket) => {
        this.notify.success(this.l('SavedSuccessfully'));
        this.saved.emit(ticket);
        this.modalRef.hide();
      });
  }
}
