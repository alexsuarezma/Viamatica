import { ChangeDetectionStrategy, Component, Injector, OnInit, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, forkJoin, of } from 'rxjs';
import { catchError, finalize, map } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { VM_DESIGN_SYSTEM } from '@shared/design-system';
import {
  AttentionTypeServiceProxy,
  DashboardServiceProxy,
  DeskIndicatorDto,
  StaffIndicatorsDto,
  StringLookupDtoListResultDto,
  UserIndicatorsDto,
  UserStatusServiceProxy
} from '@shared/service-proxies/service-proxies';
import { DashboardDesksComponent } from '../dashboard-desks/dashboard-desks.component';
import { DashboardStaffComponent } from '../dashboard-staff/dashboard-staff.component';
import { DashboardUsersComponent } from '../dashboard-users/dashboard-users.component';
import {
  DASHBOARD_PRESETS,
  DashboardPreset,
  DashboardRange,
  businessToday,
  dateRangeValidator,
  presetRange
} from '../models/dashboard.models';

/**
 * Dashboard del Admin (F5-04, REQ-UI08..10). Usuarios no depende del rango; puntos y personal se
 * consultan con el rango aplicado (por defecto hoy, validado antes de llamar al API: `DateRangeInvalid`).
 */
@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [ReactiveFormsModule, DashboardUsersComponent, DashboardDesksComponent, DashboardStaffComponent, ...VM_DESIGN_SYSTEM],
  templateUrl: './dashboard.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DashboardComponent extends AppComponentBase implements OnInit {
  private readonly dashboardService = inject(DashboardServiceProxy);
  private readonly attentionTypeService = inject(AttentionTypeServiceProxy);
  private readonly userStatusService = inject(UserStatusServiceProxy);

  readonly presets = DASHBOARD_PRESETS;
  readonly today = businessToday();

  readonly form = new FormGroup({
    from: new FormControl<string | null>(this.today, [Validators.required, dateRangeValidator('from', 'to', () => this.l('DateRangeInvalid'))]),
    to: new FormControl<string | null>(this.today, [Validators.required, dateRangeValidator('from', 'to', () => this.l('DateRangeInvalid'))])
  });

  /** Rango aplicado a las consultas (el del formulario puede estar sin aplicar o ser inválido). */
  readonly range = signal<DashboardRange>({ from: this.today, to: this.today });
  readonly activePreset = signal<DashboardPreset | null>('today');

  readonly users = signal<UserIndicatorsDto | null>(null);
  readonly usersLoading = signal(true);
  readonly usersError = signal(false);

  readonly desks = signal<DeskIndicatorDto[]>([]);
  readonly staff = signal<StaffIndicatorsDto | null>(null);
  readonly rangeLoading = signal(true);
  readonly rangeError = signal(false);

  readonly attentionTypeNames = signal<Record<string, string>>({});
  readonly statusNames = signal<Record<string, string>>({});

  constructor(injector: Injector) {
    super(injector);
    // Al cambiar una fecha se revalida la otra (el error de rango se muestra en ambas)
    this.form.controls.from.valueChanges.subscribe(() => this.form.controls.to.updateValueAndValidity({ emitEvent: false }));
    this.form.controls.to.valueChanges.subscribe(() => this.form.controls.from.updateValueAndValidity({ emitEvent: false }));
  }

  ngOnInit(): void {
    this.loadLookups();
    this.loadUsers();
    this.loadRange();
  }

  applyPreset(preset: DashboardPreset): void {
    const range = presetRange(preset, this.today);
    this.form.setValue({ from: range.from, to: range.to });
    this.activePreset.set(preset);
    this.apply();
  }

  /** Valida y aplica el rango del formulario; si es inválido muestra el error en ambos campos y no consulta. */
  apply(): void {
    this.form.markAllAsTouched();
    this.form.controls.from.updateValueAndValidity();
    this.form.controls.to.updateValueAndValidity();
    if (this.form.invalid) {
      return;
    }
    const { from, to } = this.form.getRawValue();
    const matching = this.presets.find((p) => {
      const r = presetRange(p.id, this.today);
      return r.from === from && r.to === to;
    });
    this.activePreset.set(matching?.id ?? null);
    this.range.set({ from: from!, to: to! });
    this.loadRange();
  }

  /** Reintenta lo que falló conservando el rango aplicado. */
  retry(): void {
    if (this.usersError()) {
      this.loadUsers();
    }
    if (this.rangeError()) {
      this.loadRange();
    }
  }

  private loadUsers(): void {
    this.usersLoading.set(true);
    this.usersError.set(false);
    this.dashboardService
      .getUserIndicators()
      .pipe(finalize(() => this.usersLoading.set(false)))
      .subscribe({
        next: (result) => this.users.set(result),
        error: () => this.usersError.set(true)
      });
  }

  private loadRange(): void {
    const { from, to } = this.range();
    this.rangeLoading.set(true);
    this.rangeError.set(false);
    forkJoin([this.dashboardService.getDeskIndicators(from, to), this.dashboardService.getStaffIndicators(from, to)])
      .pipe(finalize(() => this.rangeLoading.set(false)))
      .subscribe({
        next: ([desks, staff]) => {
          this.desks.set(desks.items ?? []);
          this.staff.set(staff);
        },
        error: () => this.rangeError.set(true)
      });
  }

  /** Nombres de tipos de atención y estados de usuario; si fallan se muestran los códigos. */
  private loadLookups(): void {
    forkJoin([this.toNames(this.attentionTypeService.getLookup()), this.toNames(this.userStatusService.getLookup())]).subscribe(
      ([types, statuses]) => {
        this.attentionTypeNames.set(types);
        this.statusNames.set(statuses);
      }
    );
  }

  private toNames(source: Observable<StringLookupDtoListResultDto>): Observable<Record<string, string>> {
    return source.pipe(
      map((result) => Object.fromEntries((result.items ?? []).map((i) => [i.id ?? '', i.displayName ?? ''])) as Record<string, string>),
      catchError(() => of({} as Record<string, string>))
    );
  }
}
