// Design system vm-* — punto de entrada único
export * from './core/vm-localizer';
export * from './core/vm-field-context';
export * from './core/vm-value-accessor';
export * from './validators/vm-validators';
export * from './services/vm-confirm.service';
export * from './services/vm-notify.service';
export * from './loading/vm-loading-bar.component';
export * from './loading/vm-busy.directive';
export * from './pagination/vm-pagination.component';
export * from './page-toolbar/vm-page-toolbar.component';
export * from './data-grid/vm-data-grid.models';
export * from './data-grid/vm-data-grid.component';
export * from './form-field/vm-form-field.component';
export * from './input/vm-input.component';
export * from './select/vm-select.component';
export * from './date/vm-date.component';
export * from './switch/vm-switch.component';
export * from './status-badge/vm-status-badge.component';
export * from './stat-card/vm-stat-card.component';
export * from './empty-state/vm-empty-state.component';
export * from './modal/vm-modal-header.component';
export * from './modal/vm-modal-footer.component';
export * from './password-requirements/vm-password-requirements.component';
export * from './desk-session-badge/vm-desk-session-badge.component';
export * from './desk-card/vm-desk-card.component';
export * from './option-card/vm-option-card.component';
export * from './ticket-code/vm-ticket-code.component';
export * from './stepper/vm-stepper.component';
export * from './reason-dialog/vm-reason-dialog.component';
export * from './reason-dialog/vm-reason-dialog.service';
export * from './format/vm-format.pipes';

import { VmBusyDirective } from './loading/vm-busy.directive';
import { VmLoadingBarComponent } from './loading/vm-loading-bar.component';
import { VmPaginationComponent } from './pagination/vm-pagination.component';
import { VmPageToolbarComponent } from './page-toolbar/vm-page-toolbar.component';
import { VmCellDirective, VmRowActionsDirective } from './data-grid/vm-data-grid.models';
import { VmDataGridComponent } from './data-grid/vm-data-grid.component';
import { VmFormFieldComponent } from './form-field/vm-form-field.component';
import { VmInputComponent } from './input/vm-input.component';
import { VmSelectComponent } from './select/vm-select.component';
import { VmDateComponent } from './date/vm-date.component';
import { VmSwitchComponent } from './switch/vm-switch.component';
import { VmStatusBadgeComponent } from './status-badge/vm-status-badge.component';
import { VmStatCardComponent } from './stat-card/vm-stat-card.component';
import { VmEmptyStateComponent } from './empty-state/vm-empty-state.component';
import { VmModalHeaderComponent } from './modal/vm-modal-header.component';
import { VmModalFooterComponent } from './modal/vm-modal-footer.component';
import { VmPasswordRequirementsComponent } from './password-requirements/vm-password-requirements.component';
import { VmDeskSessionBadgeComponent } from './desk-session-badge/vm-desk-session-badge.component';
import { VmCatalogPageComponent } from './catalog-page/vm-catalog-page.component';
import { VmCatalogEditModalComponent } from './catalog-edit-modal/vm-catalog-edit-modal.component';
import { VmDeskCardComponent } from './desk-card/vm-desk-card.component';
import { VmOptionCardComponent } from './option-card/vm-option-card.component';
import { VmTicketCodeComponent } from './ticket-code/vm-ticket-code.component';
import { VmStepperComponent } from './stepper/vm-stepper.component';
import { VmBusinessDatePipe, VmInstantPipe, VmMoneyPipe } from './format/vm-format.pipes';

/** Todos los componentes y directivas standalone, para `imports: [...VM_DESIGN_SYSTEM]` o `SharedModule`. */
export const VM_DESIGN_SYSTEM = [
  VmBusyDirective,
  VmLoadingBarComponent,
  VmPaginationComponent,
  VmPageToolbarComponent,
  VmCellDirective,
  VmRowActionsDirective,
  VmDataGridComponent,
  VmFormFieldComponent,
  VmInputComponent,
  VmSelectComponent,
  VmDateComponent,
  VmSwitchComponent,
  VmStatusBadgeComponent,
  VmStatCardComponent,
  VmEmptyStateComponent,
  VmModalHeaderComponent,
  VmModalFooterComponent,
  VmPasswordRequirementsComponent,
  VmDeskSessionBadgeComponent,
  VmCatalogPageComponent,
  VmCatalogEditModalComponent,
  VmDeskCardComponent,
  VmOptionCardComponent,
  VmTicketCodeComponent,
  VmStepperComponent,
  VmInstantPipe,
  VmBusinessDatePipe,
  VmMoneyPipe
] as const;

// F4-09: catálogo genérico
export * from './catalog-page/vm-catalog-page.models';
export * from './catalog-page/vm-catalog-page.component';
export * from './catalog-edit-modal/vm-catalog-edit-modal.component';

// F5-02: carga masiva
export * from './file-upload/vm-file-upload.component';
export * from './import-result/vm-import-result.models';
export * from './import-result/vm-import-result.component';
// F5-04: gráficos (ng-apexcharts). NO se reexporta aquí: el barril lo importan casi todas las pantallas y
// arrastraría apexcharts (~550 kB) a su chunk compartido. Importar desde '@shared/design-system/chart'.
