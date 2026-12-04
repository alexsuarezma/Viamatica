import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, signal } from '@angular/core';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { finalize } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import {
  VmBusinessDatePipe,
  VmEmptyStateComponent,
  VmInstantPipe,
  VmModalHeaderComponent,
  VmMoneyPipe,
  VmStatusBadgeComponent
} from '@shared/design-system';
import { MemberHistoryDto, MemberServiceProxy } from '@shared/service-proxies/service-proxies';

type HistoryTab = 'memberships' | 'payments' | 'paymentMethodChanges' | 'attentions';

/** Historial del socio por pestañas (membresías, pagos, formas de pago y atenciones). `initialState: { memberId }`. */
@Component({
  selector: 'app-member-history-dialog',
  standalone: true,
  imports: [VmModalHeaderComponent, VmStatusBadgeComponent, VmEmptyStateComponent, VmInstantPipe, VmBusinessDatePipe, VmMoneyPipe],
  templateUrl: './member-history-dialog.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class MemberHistoryDialogComponent extends AppComponentBase implements OnInit {
  readonly modalRef = inject(BsModalRef);
  private readonly members = inject(MemberServiceProxy);

  /** Lo asigna `initialState`. */
  memberId = 0;

  readonly tabs: { id: HistoryTab; label: string }[] = [
    { id: 'memberships', label: 'Members.Tab.Memberships' },
    { id: 'payments', label: 'Members.Tab.Payments' },
    { id: 'paymentMethodChanges', label: 'Members.Tab.PaymentMethodChanges' },
    { id: 'attentions', label: 'Members.Tab.Attentions' }
  ];

  readonly tab = signal<HistoryTab>('memberships');
  readonly history = signal<MemberHistoryDto | null>(null);
  readonly loading = signal(true);
  readonly error = signal(false);

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.members
      .getHistory(this.memberId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({ next: (h) => this.history.set(h), error: () => this.error.set(true) });
  }

  count(tab: HistoryTab): number {
    return this.history()?.[tab]?.length ?? 0;
  }
}
