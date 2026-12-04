import {
  Component,
  OnDestroy,
  OnInit,
  ViewEncapsulation,
  Injector,
  Renderer2
} from '@angular/core';
import { AppComponentBase } from '@shared/app-component-base';
import { applyBodyLayout, AUTH_BODY_LAYOUT } from '@shared/layout/body-layout';

@Component({
  templateUrl: './account.component.html',
  styleUrl: './account.component.scss',
  encapsulation: ViewEncapsulation.None
})
export class AccountComponent extends AppComponentBase implements OnInit, OnDestroy {
  private _removeBodyLayout: () => void = () => {};

  constructor(injector: Injector, private renderer: Renderer2) {
    super(injector);
  }

  ngOnInit(): void {
    this._removeBodyLayout = applyBodyLayout(this.renderer, AUTH_BODY_LAYOUT);
  }

  ngOnDestroy(): void {
    this._removeBodyLayout();
  }
}
