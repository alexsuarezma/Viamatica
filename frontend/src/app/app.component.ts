import { AfterViewInit, Component, Injector, OnDestroy, OnInit, Renderer2 } from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { SignalRAspNetCoreHelper } from '@shared/helpers/SignalRAspNetCoreHelper';
import { applyBodyLayout, BACKOFFICE_BODY_LAYOUT } from '@shared/layout/body-layout';
import { initMetronicComponents } from '@shared/layout/metronic-init';

/** Layout del backoffice (Metronic demo27): header, sidebar, contenido y footer. */
@Component({
  templateUrl: './app.component.html'
})
export class AppComponent extends AppComponentBase implements OnInit, AfterViewInit, OnDestroy {
  private _removeBodyLayout: () => void = () => {};

  constructor(
    injector: Injector,
    private renderer: Renderer2
  ) {
    super(injector);
  }

  ngOnInit(): void {
    this._removeBodyLayout = applyBodyLayout(this.renderer, BACKOFFICE_BODY_LAYOUT);

    SignalRAspNetCoreHelper.initSignalR();

    abp.event.on('abp.notifications.received', (userNotification) => {
      abp.notifications.showUiNotifyForUserNotification(userNotification);

      // Desktop notification
      Push.create('AbpZeroTemplate', {
        body: userNotification.notification.data.message,
        icon: abp.appPath + 'assets/app-logo-small.png',
        timeout: 6000,
        onClick: function () {
          window.focus();
          this.close();
        }
      });
    });
  }

  ngAfterViewInit(): void {
    initMetronicComponents();
  }

  ngOnDestroy(): void {
    this._removeBodyLayout();
  }
}
