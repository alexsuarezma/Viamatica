import { Component, ChangeDetectionStrategy, OnInit, inject } from '@angular/core';
import { PermissionCheckerService } from 'abp-ng2-module';
import { LayoutStoreService } from '@shared/layout/layout-store.service';
import { DeskSessionStore } from '@shared/layout/desk-session-store.service';

@Component({
  selector: 'app-header',
  templateUrl: './header.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class HeaderComponent implements OnInit {
  readonly pageTitle = inject(LayoutStoreService).pageTitle;
  readonly deskSession = inject(DeskSessionStore);

  /** Sólo el Asesor opera en un punto de atención: sólo a él se le muestra el badge. */
  readonly isAdvisor = inject(PermissionCheckerService).isGranted('Pages.Attention.Attentions');

  /** Fecha larga en es-EC, p. ej. "Jueves, 4 de diciembre de 2026". */
  readonly today = capitalize(
    new Date().toLocaleDateString('es-EC', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })
  );

  ngOnInit(): void {
    if (this.isAdvisor) {
      this.deskSession.refresh();
    }
  }
}

function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}