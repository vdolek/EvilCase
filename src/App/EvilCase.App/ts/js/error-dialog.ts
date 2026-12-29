// The dialog for an unexpected error. index.html loads it first, so it also covers a runtime that fails to start or
// dies, and it is built from the DOM with the app's classes. .NET imports the same module instance.
import { writeText } from './clipboard.js';
import {
    apiPath,
    browserName,
    isIgnored,
    isUnexpected,
    reportRows,
    reportText,
    statusText,
    traceIdOf,
    withoutParameters,
    type ErrorReport,
} from './error-report.js';
import { ignore } from './ignore.js';
import { lockScroll, unlockScroll } from './scroll-lock.js';

// The paths of AppIcons; keep them in sync.
const icons = {
    alert: '<path d="M12 9v4"/><path d="M10.363 3.591l-8.106 13.534a1.914 1.914 0 0 0 1.636 2.871h16.214a1.914 1.914 0 0 0 1.636-2.87l-8.106-13.536a1.914 1.914 0 0 0-3.274 0z"/><path d="M12 16h.01"/>',
    check: '<path d="M5 12l5 5l10-10"/>',
    down: '<path d="M6 9l6 6l6-6"/>',
    right: '<path d="M9 6l6 6l-6 6"/>',
    copy: '<path d="M7 9.667a2.667 2.667 0 0 1 2.667-2.667h8.666a2.667 2.667 0 0 1 2.667 2.667v8.666a2.667 2.667 0 0 1-2.667 2.667h-8.666a2.667 2.667 0 0 1-2.667-2.667z"/><path d="M4.012 16.737a2.005 2.005 0 0 1-1.012-1.737v-10c0-1.1.9-2 2-2h10c.75 0 1.158.385 1.5 1"/>',
    refresh: '<path d="M20 11a8.1 8.1 0 0 0-15.5-2m-.5-4v4h4"/><path d="M4 13a8.1 8.1 0 0 0 15.5 2m.5 4v-4h-4"/>',
    x: '<path d="M18 6l-12 12"/><path d="M6 6l12 12"/>',
};

const summaries = {
    server: 'Server neočekávaně selhal a požadavek nedokončil.',
    browser: 'Aplikace narazila na chybu, se kterou nepočítala.',
};

// Set by .NET; a runtime that never started leaves the row out.
let version: string | null = null;

// One dialog at a time: a further error changes nothing and opens nothing after it closes.
let open = false;

// Values that read as code.
const technical = new Set(['Chyba', 'ID trasy', 'Požadavek', 'Stránka']);

function element<K extends keyof HTMLElementTagNameMap>(tag: K, className = '', text = '') {
    const created = document.createElement(tag);
    created.className = className;
    created.textContent = text;

    return created;
}

function icon(paths: string) {
    const holder = element('span', 'ec-error-icon-holder');
    holder.innerHTML = `<svg class="ec-icon ec-icon-md" viewBox="0 0 24 24" aria-hidden="true" focusable="false">${paths}</svg>`;

    return holder;
}

function button(className: string, paths: string, label: string, onClick: () => void) {
    const created = element('button', className);
    const text = element('span', '', label);
    created.type = 'button';
    created.append(icon(paths));
    // An empty text would leave its gap beside a lone icon.
    if (label) created.append(text);
    created.addEventListener('click', onClick);

    return { element: created, text };
}

function build(report: ErrorReport) {
    const dialog = element('dialog', 'ec-modal ec-error-dialog');
    dialog.setAttribute('aria-label', 'Něco se pokazilo');
    const close = () => {
        dialog.close();
    };
    const reload = () => {
        location.reload();
    };

    const header = element('div', 'ec-modal-header');
    const mark = icon(icons.alert);
    mark.className = 'ec-error-mark';
    const cross = button('ec-button ec-button-ghost ec-button-compact ec-button-icon', icons.x, '', close).element;
    cross.setAttribute('aria-label', 'Zavřít');
    header.append(mark, element('h2', 'ec-modal-title', 'Něco se pokazilo'), cross);

    const details = element('div', 'ec-error-details');
    details.hidden = true;
    const list = element('dl');
    for (const [label, value] of reportRows(report)) {
        list.append(element('dt', '', label), element('dd', technical.has(label) ? 'ec-error-code' : '', value));
    }
    details.append(list);
    if (report.stack) details.append(element('pre', 'ec-error-stack', report.stack));

    const disclosure = button('ec-error-link', icons.right, 'Podrobnosti', () => {
        details.hidden = !details.hidden;
        disclosure.element.setAttribute('aria-expanded', String(!details.hidden));
        disclosure.element.firstElementChild?.replaceWith(icon(details.hidden ? icons.right : icons.down));
    });
    disclosure.element.setAttribute('aria-expanded', 'false');

    let shown = 0;
    const copy = button('ec-error-link', icons.copy, 'Kopírovat', () => {
        writeText(reportText(report)).then(() => {
            const round = ++shown;
            copy.text.textContent = 'Zkopírováno';
            copy.element.firstElementChild?.replaceWith(icon(icons.check));
            setTimeout(() => {
                if (round !== shown) return;
                copy.text.textContent = 'Kopírovat';
                copy.element.firstElementChild?.replaceWith(icon(icons.copy));
            }, 2000);
        }, ignore);
    });
    copy.element.setAttribute('aria-live', 'polite');

    const actions = element('div', 'ec-error-actions');
    actions.append(disclosure.element, copy.element);

    const body = element('div', 'ec-modal-body');
    body.append(element('p', '', summaries[report.kind]), actions, details);

    // A server error leaves the page usable, a browser error does not.
    const server = report.kind === 'server';
    const primary = 'ec-button ec-button-primary ec-button-standard';
    const secondary = 'ec-button ec-button-secondary ec-button-standard';
    const footer = element('div', 'ec-modal-footer');
    footer.append(
        button(
            secondary,
            server ? icons.refresh : icons.x,
            server ? 'Načíst stránku znovu' : 'Zavřít',
            server ? reload : close,
        ).element,
        button(
            primary,
            server ? icons.x : icons.refresh,
            server ? 'Zavřít' : 'Načíst stránku znovu',
            server ? close : reload,
        ).element,
    );

    const frame = element('div', 'ec-modal-frame');
    frame.append(header, body, footer);
    dialog.append(frame);

    return dialog;
}

function show(report: Omit<ErrorReport, 'page' | 'time' | 'browser' | 'version'>) {
    if (open) return;

    // Showing must never raise another error that asks to be shown.
    try {
        const dialog = build({
            ...report,
            error: withoutParameters(report.error),
            stack: report.stack ? withoutParameters(report.stack, true) : null,
            page: location.pathname,
            time: new Date().toLocaleString('cs-CZ'),
            version,
            browser: browserName(navigator.userAgent),
        });
        dialog.addEventListener('close', () => {
            unlockScroll(dialog);
            open = false;
            dialog.remove();
        });
        document.body.append(dialog);
        dialog.showModal();
        lockScroll(dialog);
        open = true;
    } catch (failure) {
        console.warn('The error dialog could not be shown', failure);
    }
}

export function setVersion(value: string) {
    version = value;
}

export function showBrowserError(name: string, message: string, stack: string | null) {
    show({ kind: 'browser', error: `${name}: ${message}`, stack });
}

function showThrown(error: unknown, message: string) {
    if (isIgnored(error, message)) return;

    if (error instanceof Error) showBrowserError(error.name, error.message, error.stack ?? null);
    else showBrowserError('Error', message, null);
}

window.addEventListener('error', (event) => {
    showThrown(event.error, event.message);
});

window.addEventListener('unhandledrejection', (event) => {
    showThrown(event.reason, String(event.reason));
});

async function showResponse(response: Response, method: string, path: string) {
    // A proxy answers without Problem Details.
    const problem: unknown = await response.json().catch(() => null);

    show({
        kind: 'server',
        error: statusText(response.status),
        traceId: traceIdOf(problem),
        request: `${method} ${path}`,
    });
}

// Every call of the API goes through here: the generated clients, the early refresh and the app's modules.
const send = window.fetch.bind(window);
window.fetch = async (input, init) => {
    const response = await send(input, init);

    if (isUnexpected(response.status, response.headers.get('Content-Type'))) {
        const request = input instanceof Request ? input : null;
        const path = apiPath(input instanceof Request ? input.url : input.toString(), document.baseURI);

        if (path !== null) {
            const method = (init?.method ?? request?.method ?? 'GET').toUpperCase();
            void showResponse(response.clone(), method, path);
        }
    }

    return response;
};
