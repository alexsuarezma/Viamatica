import {
    DrawerComponent,
    MenuComponent,
    ScrollComponent,
    ToggleComponent
} from '_metronic/kt/components';

/**
 * Inicializa los componentes JS de Metronic (drawer móvil, menús desplegables, scroll, toggles)
 * sobre el DOM ya renderizado. Llamar en ngAfterViewInit de cada layout.
 */
export function initMetronicComponents(): void {
    setTimeout(() => {
        ToggleComponent.bootstrap();
        DrawerComponent.bootstrap();
        MenuComponent.bootstrap();
        ScrollComponent.bootstrap();
    });
}
