import { provideExperimentalZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { VmLocalizer } from '../core/vm-localizer';
import { VmDataGridComponent } from './vm-data-grid.component';
import { VmColumn } from './vm-data-grid.models';

describe('VmDataGridComponent', () => {
  let fixture: ComponentFixture<VmDataGridComponent>;
  const el = () => fixture.nativeElement as HTMLElement;
  const flush = async () => {
    fixture.detectChanges();
    await fixture.whenStable();
  };

  const columns: VmColumn[] = [
    { field: 'name', header: 'Name', sortable: true },
    { field: 'email', header: 'EmailAddress' }
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [VmDataGridComponent],
      providers: [
        provideExperimentalZonelessChangeDetection(),
        { provide: VmLocalizer, useValue: { l: (key: string, ...args: unknown[]) => [key, ...args].join('|') } }
      ]
    });
    fixture = TestBed.createComponent(VmDataGridComponent);
    fixture.componentRef.setInput('columns', columns);
  });

  it('muestra el estado vacío cuando no hay filas', async () => {
    fixture.componentRef.setInput('rows', []);
    await flush();
    expect(el().textContent).toContain('NoRecordsFound');
    expect(el().querySelectorAll('tbody tr').length).toBe(1);
  });

  it('muestra el estado de error y emite retry', async () => {
    let retried = false;
    fixture.componentInstance.retry.subscribe(() => (retried = true));
    fixture.componentRef.setInput('error', true);
    await flush();
    expect(el().textContent).toContain('ErrorLoadingData');

    (el().querySelector('tbody button') as HTMLButtonElement).click();
    expect(retried).toBeTrue();
  });

  it('muestra filas de carga (skeleton) mientras carga sin datos', async () => {
    fixture.componentRef.setInput('loading', true);
    await flush();
    expect(el().querySelectorAll('tbody tr[aria-hidden="true"]').length).toBe(5);
    expect(el().textContent).not.toContain('NoRecordsFound');
  });

  it('renderiza las filas y emite pageChange desde el paginador', async () => {
    const pages: number[] = [];
    fixture.componentInstance.pageChange.subscribe((p: number) => pages.push(p));
    fixture.componentRef.setInput('rows', [{ name: 'Ana', email: 'a@x.com' }, { name: 'Luis', email: 'l@x.com' }]);
    fixture.componentRef.setInput('total', 25);
    fixture.componentRef.setInput('pageSize', 10);
    fixture.componentRef.setInput('page', 1);
    await flush();

    expect(el().querySelectorAll('tbody tr').length).toBe(2);
    expect(el().textContent).toContain('Ana');
    expect(el().textContent).toContain('TotalRecordsCount|25');

    const next = Array.from(el().querySelectorAll<HTMLButtonElement>('.page-link')).find((b) => b.textContent?.trim() === '2')!;
    next.click();
    expect(pages).toEqual([2]);
  });

  it('emite sortChange alternando la dirección', async () => {
    const sorts: { field: string; direction: string }[] = [];
    fixture.componentInstance.sortChange.subscribe((s) => sorts.push(s));
    fixture.componentRef.setInput('rows', [{ name: 'Ana', email: 'a@x.com' }]);
    fixture.componentRef.setInput('sortField', 'name');
    fixture.componentRef.setInput('sortDirection', 'asc');
    await flush();

    (el().querySelector('thead button') as HTMLButtonElement).click();
    expect(sorts).toEqual([{ field: 'name', direction: 'desc' }]);
  });
});
