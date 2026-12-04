import { Renderer2 } from '@angular/core';

/**
 * Clases y atributos data-kt-app-* que Metronic lee del <body> para armar cada layout.
 */
export interface BodyLayout {
    classes: string[];
    attributes: Record<string, string>;
}

/** Backoffice (demo27): sidebar fijo que empuja header y footer. El título de página va en el header. */
export const BACKOFFICE_BODY_LAYOUT: BodyLayout = {
    classes: ['app-default'],
    attributes: {
        'data-kt-app-header-fixed-mobile': 'true',
        'data-kt-app-sidebar-enabled': 'true',
        'data-kt-app-sidebar-fixed': 'true',
        'data-kt-app-sidebar-push-header': 'true',
        'data-kt-app-sidebar-push-footer': 'true'
    }
};

/** App del cliente: solo header fijo con menú horizontal. */
export const CUSTOMER_BODY_LAYOUT: BodyLayout = {
    classes: ['app-default'],
    attributes: {
        'data-kt-app-header-fixed': 'true',
        'data-kt-app-header-fixed-mobile': 'true'
    }
};

/** Pantallas de autenticación: página en blanco. */
export const AUTH_BODY_LAYOUT: BodyLayout = {
    classes: ['app-blank'],
    attributes: {}
};

/**
 * Aplica el layout al body y devuelve la función que lo revierte (llamarla en ngOnDestroy).
 */
export function applyBodyLayout(renderer: Renderer2, layout: BodyLayout): () => void {
    const body = document.body;

    layout.classes.forEach((c) => renderer.addClass(body, c));
    Object.entries(layout.attributes).forEach(([name, value]) => renderer.setAttribute(body, name, value));

    return () => {
        layout.classes.forEach((c) => renderer.removeClass(body, c));
        Object.keys(layout.attributes).forEach((name) => renderer.removeAttribute(body, name));
    };
}
