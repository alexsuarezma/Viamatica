import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vmTestProviders } from './core/testing';
import { VmBusyDirective } from './loading/vm-busy.directive';
import { VmModalFooterComponent } from './modal/vm-modal-footer.component';
import { VmModalHeaderComponent } from './modal/vm-modal-header.component';
import { VmStatusBadgeComponent } from './status-badge/vm-status-badge.component';

@Component({
  standalone: true,
  imports: [VmBusyDirective, VmModalHeaderComponent, VmModalFooterComponent, VmStatusBadgeComponent],
  template: `
    <div id="blk" [vmBusy]="busy()">contenido</div>
    <vm-modal-header title="Crear" subtitle="Sub" icon="ki-user" (onCloseClick)="closed = $event"></vm-modal-header>
    <vm-modal-header title="Editar" avatarText="AB"></vm-modal-header>
    <vm-modal-footer [showRequiredNote]="true" [saving]="saving()" [saveDisabled]="saveDisabled()" (onCancelClick)="cancelled = $event"></vm-modal-footer>
    <vm-status-badge status="ACT" label="Activo"></vm-status-badge>
    <vm-status-badge status="BLO"></vm-status-badge>
    <vm-status-badge status="XYZ"></vm-status-badge>
  `
})
class HostComponent {
  busy = signal(false);
  saving = signal(false);
  saveDisabled = signal(false);
  closed: MouseEvent | null = null;
  cancelled: MouseEvent | null = null;
}

describe('Componentes de presentación vm-*', () => {
  let fixture: ComponentFixture<HostComponent>;
  let host: HostComponent;
  const root = () => fixture.nativeElement as HTMLElement;
  const flush = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({ imports: [HostComponent], providers: vmTestProviders() });
    fixture = TestBed.createComponent(HostComponent);
    host = fixture.componentInstance;
    await flush();
  });

  describe('vmBusy', () => {
    it('agrega y quita el overlay según la señal', async () => {
      const block = root().querySelector('#blk')!;
      expect(block.querySelector('.vm-busy__overlay')).toBeNull();

      host.busy.set(true);
      await flush();
      expect(block.classList).toContain('vm-busy');
      expect(block.getAttribute('aria-busy')).toBe('true');
      expect(block.querySelectorAll('.vm-busy__overlay').length).toBe(1);

      host.busy.set(false);
      await flush();
      expect(block.classList).not.toContain('vm-busy');
      expect(block.querySelector('.vm-busy__overlay')).toBeNull();
    });
  });

  describe('vm-modal-header', () => {
    it('muestra título, subtítulo e ícono, o iniciales si hay avatarText', () => {
      const headers = root().querySelectorAll('vm-modal-header');
      expect(headers[0].textContent).toContain('Crear');
      expect(headers[0].textContent).toContain('Sub');
      expect(headers[0].querySelector('i.ki-user')).not.toBeNull();
      expect(headers[1].textContent).toContain('AB');
      expect(headers[1].querySelector('.symbol-circle')).not.toBeNull();
    });

    it('emite onCloseClick con el MouseEvent', () => {
      root().querySelector<HTMLButtonElement>('vm-modal-header button')!.click();
      expect(host.closed instanceof MouseEvent).toBeTrue();
    });
  });

  describe('vm-modal-footer', () => {
    const buttons = () => root().querySelectorAll<HTMLButtonElement>('vm-modal-footer button');

    it('muestra la nota de campos obligatorios y etiquetas por defecto', () => {
      expect(root().querySelector('vm-modal-footer')!.textContent).toContain('RequiredFields');
      expect(buttons()[0].textContent).toContain('Cancel');
      expect(buttons()[1].textContent).toContain('Save');
      expect(buttons()[1].type).toBe('submit');
    });

    it('emite onCancelClick', () => {
      buttons()[0].click();
      expect(host.cancelled instanceof MouseEvent).toBeTrue();
    });

    it('saving bloquea ambos botones y muestra spinner', async () => {
      host.saving.set(true);
      await flush();
      expect(buttons()[0].disabled).toBeTrue();
      expect(buttons()[1].disabled).toBeTrue();
      expect(buttons()[1].querySelector('.spinner-border')).not.toBeNull();
    });

    it('saveDisabled bloquea sólo guardar', async () => {
      host.saveDisabled.set(true);
      await flush();
      expect(buttons()[0].disabled).toBeFalse();
      expect(buttons()[1].disabled).toBeTrue();
    });
  });

  describe('vm-status-badge', () => {
    it('usa el tono del código y el label, o el código si no hay label', () => {
      const badges = root().querySelectorAll('vm-status-badge .badge');
      expect(badges[0].classList).toContain('badge-light-success');
      expect(badges[0].textContent).toContain('Activo');
      expect(badges[1].classList).toContain('badge-light-danger');
      expect(badges[1].textContent).toContain('BLO');
    });

    it('un código desconocido cae en secondary', () => {
      const badges = root().querySelectorAll('vm-status-badge .badge');
      expect(badges[2].classList).toContain('badge-light-secondary');
    });
  });
});
