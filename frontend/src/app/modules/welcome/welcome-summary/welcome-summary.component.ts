import { ChangeDetectionStrategy, Component, Injector, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError, finalize, map, switchMap } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM, VmColumn } from '@shared/design-system';
import { DeskSessionStore } from '@shared/layout/desk-session-store.service';
import {
  PendingUserDto,
  UserStatusServiceProxy,
  WelcomeServiceProxy,
  WelcomeSummaryDto
} from '@shared/service-proxies/service-proxies';
import { WELCOME_SCOPES, WelcomeUserRow } from '../models/welcome.models';

const DATE_TIME_FORMAT = 'DD/MM/YYYY HH:mm';

/**
 * Bienvenida por rol (REQ-UI05..07, S-34, S-54). Un único `Welcome.GetSummary` alimenta la pantalla;
 * el Supervisor además resuelve la descripción de los estados con `UserStatus.GetLookup`.
 */
@Component({
  selector: 'app-welcome-summary',
  standalone: true,
  imports: [RouterLink, ...VM_DESIGN_SYSTEM],
  templateUrl: './welcome-summary.component.html',
  styleUrl: './welcome-summary.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class WelcomeSummaryComponent extends AppComponentBase implements OnInit {
  private readonly welcomeService = inject(WelcomeServiceProxy);
  private readonly userStatusService = inject(UserStatusServiceProxy);
  readonly deskSession = inject(DeskSessionStore);

  readonly scopes = WELCOME_SCOPES;

  readonly loading = signal(true);
  readonly error = signal(false);
  readonly summary = signal<WelcomeSummaryDto | null>(null);
  private readonly statusNames = signal<Record<string, string>>({});

  readonly scope = computed(() => this.summary()?.scope ?? WELCOME_SCOPES.none);
  readonly user = computed(() => this.summary()?.user ?? null);

  readonly greeting = computed(() => {
    const hour = new Date().getHours();
    return this.l(hour < 12 ? 'GoodMorning' : hour < 19 ? 'GoodAfternoon' : 'GoodEvening');
  });

  readonly summaryText = computed(() => {
    switch (this.scope()) {
      case WELCOME_SCOPES.all:
        return this.l('Welcome.SummaryAdmin');
      case WELCOME_SCOPES.supervisor:
        return this.l('Welcome.SummarySupervisor');
      case WELCOME_SCOPES.advisor:
        return this.l('Welcome.SummaryAdvisor');
      default:
        return '';
    }
  });

  readonly scopeLabel = computed(() => {
    switch (this.scope()) {
      case WELCOME_SCOPES.all:
        return this.l('Welcome.ScopeAll');
      case WELCOME_SCOPES.supervisor:
        return this.l('Welcome.ScopeSupervisor');
      case WELCOME_SCOPES.advisor:
        return this.l('Welcome.ScopeAdvisor');
      default:
        return '';
    }
  });

  readonly lastLogin = computed(() => this.user()?.lastLoginTime?.format(DATE_TIME_FORMAT) ?? '—');

  readonly pendingRows = computed(() => this.toRows(this.summary()?.pendingApprovals));
  readonly rejectionRows = computed(() => this.toRows(this.summary()?.recentRejections));

  readonly pendingColumns: VmColumn[] = [
    { field: 'user', header: 'UserName' },
    { field: 'roleName', header: 'Role' },
    { field: 'statusId', header: 'Status' },
    { field: 'date', header: 'CreatedOn' }
  ];

  readonly rejectionColumns: VmColumn[] = [
    { field: 'user', header: 'UserName' },
    { field: 'statusId', header: 'Status' },
    { field: 'rejectionReason', header: 'Welcome.RejectionReason' },
    { field: 'date', header: 'Date' }
  ];

  constructor(injector: Injector) {
    super(injector);
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.welcomeService
      .getSummary()
      .pipe(
        switchMap((summary) =>
          summary.scope === WELCOME_SCOPES.supervisor
            ? forkJoin([of(summary), this.loadStatusNames()])
            : of([summary, null] as const)
        ),
        finalize(() => this.loading.set(false))
      )
      .subscribe({
        next: ([summary, statusNames]) => {
          if (statusNames) {
            this.statusNames.set(statusNames);
          }
          this.summary.set(summary);
        },
        error: () => this.error.set(true)
      });
  }

  /** Descripción de cada estado de usuario; si falla se muestran los códigos. */
  private loadStatusNames() {
    return this.userStatusService.getLookup().pipe(
      map((result) => Object.fromEntries((result.items ?? []).map((s) => [s.id ?? '', s.displayName ?? ''])) as Record<string, string>),
      catchError(() => of({} as Record<string, string>))
    );
  }

  private toRows(users: PendingUserDto[] | undefined): WelcomeUserRow[] {
    const names = this.statusNames();
    return (users ?? []).map((u) => ({
      id: u.id,
      user: u.userName ?? '',
      fullName: u.fullName ?? '',
      roleName: u.roleName ?? '',
      statusId: u.statusId ?? '',
      statusLabel: names[u.statusId ?? ''] ?? u.statusId ?? '',
      date: u.creationTime?.format(DATE_TIME_FORMAT) ?? '',
      rejectionReason: u.rejectionReason ?? ''
    }));
  }
}
