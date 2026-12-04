import { Injectable, computed, inject, signal } from '@angular/core';
import { MenuItemDto, MenuServiceProxy } from '@shared/service-proxies/service-proxies';
import { MenuItem } from './menu-item';

export type MenuLoadState = 'loading' | 'ready' | 'error';

/** Menú lateral desde la BD (`Menu/GetMyMenu`): ya viene filtrado por rol y por permiso. */
@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly _proxy = inject(MenuServiceProxy);

  readonly state = signal<MenuLoadState>('loading');
  readonly items = signal<MenuItem[]>([]);

  /** Ruta → texto del ítem, para el título del header. */
  readonly titles = computed(() => {
    const map = new Map<string, string>();
    const walk = (list: MenuItem[]) =>
      list.forEach((item) => {
        if (item.route) {
          map.set(item.route, item.label);
        }
        walk(item.children ?? []);
      });
    walk(this.items());
    return map;
  });

  load(): void {
    this.state.set('loading');
    this._proxy.getMyMenu().subscribe({
      next: (result) => {
        this.items.set((result.items ?? []).map((dto) => toMenuItem(dto)));
        this.state.set('ready');
      },
      error: () => this.state.set('error')
    });
  }
}

function toMenuItem(dto: MenuItemDto): MenuItem {
  const children = (dto.children ?? []).map((child) => toMenuItem(child));
  return new MenuItem(dto.displayName ?? dto.name, dto.route ?? null, dto.icon ?? 'ki-outline ki-element-11', null,
    children.length ? children : null);
}
