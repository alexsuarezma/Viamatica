import { Component, Injector, ChangeDetectionStrategy } from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { appModuleAnimation } from '@shared/animations/routerTransition';

@Component({
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss',
  animations: [appModuleAnimation()],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class HomeComponent extends AppComponentBase {
  /** Saludo según la hora local: mañana, tarde o noche. */
  readonly greetingKey: string;

  constructor(injector: Injector) {
    super(injector);

    const hour = new Date().getHours();
    this.greetingKey = hour < 12 ? 'GoodMorning' : hour < 19 ? 'GoodAfternoon' : 'GoodEvening';
  }
}
