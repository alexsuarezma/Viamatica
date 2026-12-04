import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vmTestProviders } from '../core/testing';
import { VmPaginationComponent } from './vm-pagination.component';

describe('VmPaginationComponent', () => {
  let fixture: ComponentFixture<VmPaginationComponent>;
  let cmp: VmPaginationComponent;
  const el = () => fixture.nativeElement as HTMLElement;
  const labels = () => cmp.items().map((i) => i.label);
  const set = async (inputs: Record<string, unknown>) => {
    Object.entries(inputs).forEach(([k, v]) => fixture.componentRef.setInput(k, v));
    fixture.detectChanges();
    await fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [VmPaginationComponent], providers: vmTestProviders() });
    fixture = TestBed.createComponent(VmPaginationComponent);
    cmp = fixture.componentInstance;
  });

  it('con total 0 muestra una sola página', async () => {
    await set({ total: 0, page: 1 });
    expect(cmp.totalPages()).toBe(1);
    expect(labels()).toEqual(['1']);
  });

  it('total null/undefined se trata como 0', async () => {
    await set({ total: null });
    expect(cmp.totalPages()).toBe(1);
  });

  it('page mayor que totalPages se ajusta a la última', async () => {
    await set({ total: 25, pageSize: 10, page: 99 });
    expect(cmp.current()).toBe(3);
    expect(el().querySelector('.page-item.active')?.textContent?.trim()).toBe('3');
  });

  it('page menor que 1 se ajusta a 1', async () => {
    await set({ total: 25, pageSize: 10, page: -4 });
    expect(cmp.current()).toBe(1);
  });

  it('muestra elipsis cuando hay muchas páginas', async () => {
    await set({ total: 200, pageSize: 10, page: 10, maxSize: 7 });
    const l = labels();
    expect(l[0]).toBe('1');
    expect(l[l.length - 1]).toBe('20');
    expect(l).toContain('…');
    expect(l).toContain('10');
    expect(l.length).toBeLessThanOrEqual(7);
  });

  it('con maxSize par no excede el máximo y siempre incluye la actual y los extremos', async () => {
    for (const page of [1, 2, 5, 10, 19, 20]) {
      await set({ total: 200, pageSize: 10, page, maxSize: 6 });
      const l = labels();
      expect(l.length).withContext(`page ${page}`).toBeLessThanOrEqual(6);
      expect(l).toContain(String(page));
      expect(l[0]).toBe('1');
      expect(l[l.length - 1]).toBe('20');
    }
  });

  it('autoHide oculta el paginador con una sola página', async () => {
    await set({ total: 5, pageSize: 10, autoHide: true });
    expect(el().querySelector('nav')).toBeNull();
  });

  it('emite pageChange y no emite para la página actual ni fuera de rango', async () => {
    const pages: number[] = [];
    cmp.pageChange.subscribe((p) => pages.push(p));
    await set({ total: 30, pageSize: 10, page: 2 });
    cmp.go(2);
    cmp.go(0);
    cmp.go(4);
    cmp.go(null);
    cmp.go(3);
    expect(pages).toEqual([3]);
  });

  it('deshabilita anterior en la primera y siguiente en la última', async () => {
    await set({ total: 20, pageSize: 10, page: 1 });
    const buttons = el().querySelectorAll<HTMLButtonElement>('button.page-link');
    expect(buttons[0].disabled).toBeTrue();
    expect(buttons[buttons.length - 1].disabled).toBeFalse();
    await set({ page: 2 });
    const b2 = el().querySelectorAll<HTMLButtonElement>('button.page-link');
    expect(b2[b2.length - 1].disabled).toBeTrue();
  });

  it('la página activa conserva z-index 0 y aria-current', async () => {
    await set({ total: 30, pageSize: 10, page: 2 });
    const active = el().querySelector<HTMLElement>('.page-item.active')!;
    expect(active.style.zIndex).toBe('0');
    expect(active.querySelector('button')!.getAttribute('aria-current')).toBe('page');
  });
});
