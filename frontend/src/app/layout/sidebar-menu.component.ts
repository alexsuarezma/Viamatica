import { Component, Injector, OnInit, effect } from '@angular/core';
import { NavigationEnd, PRIMARY_OUTLET, Router } from '@angular/router';
import { filter } from 'rxjs/operators';
import { AppComponentBase } from '@shared/app-component-base';
import { LayoutStoreService } from '@shared/layout/layout-store.service';
import { MenuItem } from '@shared/layout/menu-item';
import { MenuService } from '@shared/layout/menu.service';

/** Menú lateral desde la BD (`Menu/GetMyMenu`, handoff shell-menu): ya viene filtrado por rol y permiso. */
@Component({
    selector: 'sidebar-menu',
    templateUrl: './sidebar-menu.component.html'
})
export class SidebarMenuComponent extends AppComponentBase implements OnInit {
    readonly menu = this._menuService;
    menuItemsMap: { [key: number]: MenuItem } = {};
    activatedMenuItems: MenuItem[] = [];
    homeRoute = '/app/welcome';
    private _currentUrl = '';

    constructor(
        injector: Injector,
        private router: Router,
        private _layoutStore: LayoutStoreService,
        private _menuService: MenuService
    ) {
        super(injector);

        // Al llegar el menú: numera los ítems y marca el activo según la URL actual.
        effect(() => {
            const items = this._menuService.items();
            this.menuItemsMap = {};
            this.patchMenuItems(items);
            this.activateByUrl(this._currentUrl || this.router.url);
        }, { allowSignalWrites: true });
    }

    get menuItems(): MenuItem[] {
        return this._menuService.items();
    }

    ngOnInit(): void {
        this._menuService.load();
        this.router.events
            .pipe(filter((event) => event instanceof NavigationEnd))
            .subscribe((event: NavigationEnd) => this.activateByUrl(event.urlAfterRedirects));
    }

    retry(): void {
        this._menuService.load();
    }

    private activateByUrl(url: string): void {
        this._currentUrl = url;
        const currentUrl = url !== '/' ? url : this.homeRoute;
        const primaryUrlSegmentGroup = this.router.parseUrl(currentUrl).root.children[PRIMARY_OUTLET];
        if (primaryUrlSegmentGroup) {
            this.activateMenuItems('/' + primaryUrlSegmentGroup.toString());
        }

        // El primer ítem activado es el más específico (la hoja)
        this._layoutStore.setPageTitle(this.activatedMenuItems[0]?.label ?? '');
    }

    patchMenuItems(items: MenuItem[], parentId?: number): void {
        items.forEach((item: MenuItem, index: number) => {
            item.id = parentId ? Number(parentId + '' + (index + 1)) : index + 1;
            if (parentId) {
                item.parentId = parentId;
            }
            this.menuItemsMap[item.id] = item;
            if (item.children) {
                this.patchMenuItems(item.children, item.id);
            }
        });
    }

    activateMenuItems(url: string): void {
        this.deactivateMenuItems(this.menuItems);
        this.activatedMenuItems = [];
        this.findMenuItemsByUrl(url, this.menuItems).forEach((item) => this.activateMenuItem(item));
    }

    deactivateMenuItems(items: MenuItem[]): void {
        items.forEach((item: MenuItem) => {
            item.isActive = false;
            item.isCollapsed = true;
            if (item.children) {
                this.deactivateMenuItems(item.children);
            }
        });
    }

    findMenuItemsByUrl(url: string, items: MenuItem[], foundedItems: MenuItem[] = []): MenuItem[] {
        items.forEach((item: MenuItem) => {
            // Coincide la ruta exacta o una ruta hija (p. ej. /app/members/12 activa /app/members)
            if (item.route && (url === item.route || url.startsWith(item.route + '/'))) {
                foundedItems.push(item);
            } else if (item.children) {
                this.findMenuItemsByUrl(url, item.children, foundedItems);
            }
        });
        return foundedItems;
    }

    activateMenuItem(item: MenuItem): void {
        item.isActive = true;
        if (item.children) {
            item.isCollapsed = false;
        }
        this.activatedMenuItems.push(item);
        if (item.parentId) {
            this.activateMenuItem(this.menuItemsMap[item.parentId]);
        }
    }
}
