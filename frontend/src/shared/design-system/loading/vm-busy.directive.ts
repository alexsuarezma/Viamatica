import { Directive, ElementRef, OnDestroy, Renderer2, effect, inject, input } from '@angular/core';

/**
 * Overlay de carga sobre un bloque: `<div [vmBusy]="saving()">…</div>`.
 * Los estilos (`.vm-busy`, `.vm-busy__overlay`) están en `assets/sass/design-system/_components.scss`.
 */
@Directive({
  selector: '[vmBusy]',
  standalone: true
})
export class VmBusyDirective implements OnDestroy {
  readonly vmBusy = input<boolean | null | undefined>(false);

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly renderer = inject(Renderer2);
  private overlay: HTMLElement | null = null;

  constructor() {
    effect(() => (this.vmBusy() ? this.show() : this.hide()));
  }

  ngOnDestroy(): void {
    this.hide();
  }

  private show(): void {
    if (this.overlay) {
      return;
    }
    const el = this.host.nativeElement;
    this.renderer.addClass(el, 'vm-busy');
    this.renderer.setAttribute(el, 'aria-busy', 'true');

    const overlay = this.renderer.createElement('div') as HTMLElement;
    this.renderer.addClass(overlay, 'vm-busy__overlay');
    const spinner = this.renderer.createElement('span') as HTMLElement;
    this.renderer.addClass(spinner, 'spinner-border');
    this.renderer.addClass(spinner, 'text-primary');
    this.renderer.setAttribute(spinner, 'role', 'status');
    this.renderer.appendChild(overlay, spinner);
    this.renderer.appendChild(el, overlay);
    this.overlay = overlay;
  }

  private hide(): void {
    if (!this.overlay) {
      return;
    }
    const el = this.host.nativeElement;
    // Remoción directa: con BrowserAnimationsModule, Renderer2.removeChild se difiere hasta el flush del
    // motor de animaciones, que en zoneless no ocurre si el effect corre fuera de un ciclo de render
    // (el overlay quedaba huérfano). El nodo lo crea esta directiva, así que no hay vista de Angular que sincronizar.
    this.overlay.remove();
    this.renderer.removeClass(el, 'vm-busy');
    this.renderer.removeAttribute(el, 'aria-busy');
    this.overlay = null;
  }
}
